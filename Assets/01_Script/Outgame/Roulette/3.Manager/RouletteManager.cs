using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 저장된 룰렛 상태와 보상 표로 Roulette를 만들고 조회·돌리기·저장을 맡는 싱글톤 클래스. UI를 모른다.
public class RouletteManager : SingletonBehaviour<RouletteManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private RouletteTableSO _rouletteTable;

    // 룰렛 상태를 불러오고 저장하는 저장소
    private IRouletteRepository _repository;

    // 룰렛 엔티티
    private Roulette _roulette;

    // 오늘 날짜를 알려 주는 시간 공급자
    private ITimeProvider _timeProvider;

    // 돌리기에 성공할 때와 앱이 포커스를 다시 얻을 때 지금 룰렛 상태를 담아 낸다
    public event Action<IReadOnlyRoulette> OnRouletteChanged;


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 1단계: 로그인한 이메일이 없으면 경고를 남기고 LoginScene을 연다.
        AccountManager account = AccountManager.Instance;
        string email = account != null ? account.Email : null;
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogWarning("로그인한 이메일이 없어 LoginScene을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 2단계: 보상 표가 연결됐는지 확인한다.
        if (_rouletteTable == null)
        {
            throw new InvalidOperationException("RouletteManager에 RouletteTableSO가 연결되지 않았습니다.");
        }

        // 3단계: 이메일을 넘겨 저장소를 만든다.
        _repository = new PlayerPrefsRouletteRepository(email);

        // 4단계: 오늘 날짜는 시스템 시계에서 얻는다.
        _timeProvider = new SystemTimeProvider();

        // 5단계: 저장된 상태를 불러와 룰렛 엔티티를 만든다.
        _roulette = LoadRoulette();
    }

    // 룰렛 상태를 읽기 전용으로 돌려준다
    public IReadOnlyRoulette Get()
    {
        return _roulette;
    }

    // 회전 연출 설정을 돌려준다
    public RouletteSpinSettings GetSpinSettings()
    {
        return _rouletteTable.SpinSettings;
    }

    // 앱이 포커스를 다시 얻으면 화면이 오늘 날짜로 다시 그리도록 룰렛 상태를 한 번 낸다
    private void OnApplicationFocus(bool hasFocus)
    {
        // 1단계: 포커스를 잃었거나 룰렛 상태를 만들지 못했으면 아무것도 하지 않는다.
        if (!hasFocus || _roulette == null)
        {
            return;
        }

        // 2단계: 지금 룰렛 상태를 이벤트로 알린다.
        OnRouletteChanged?.Invoke(_roulette);
    }

    // 오늘 돌릴 수 있는지 돌려준다
    public bool CanSpin()
    {
        // 오늘 날짜를 엔티티에 넘겨 묻는다.
        DateTime today = _timeProvider.Today;
        return _roulette.CanSpin(today);
    }

    // 오늘 남은 횟수를 돌려준다
    public int GetRemainingCount()
    {
        // 오늘 날짜를 엔티티에 넘겨 묻는다.
        DateTime today = _timeProvider.Today;
        return _roulette.GetRemainingCount(today);
    }

    // 룰렛을 돌려 결과를 정하고 저장한다. 실패하면 result는 default이고 이벤트를 내지 않는다
    public bool TrySpin(out RouletteSpinResult result)
    {
        // 1단계: 오늘 날짜와 무작위 값으로 엔티티에 돌리기를 맡긴다.
        DateTime today = _timeProvider.Today;
        double roll = UnityEngine.Random.value;
        if (!_roulette.TrySpin(today, roll, out result))
        {
            return false;
        }

        // 2단계: 사용 횟수와 센 날짜를 함께 저장한다.
        int usedCount = _roulette.UsedCount;
        DateTime usedDate = _roulette.UsedDate.Value;
        _repository.Save(usedCount, usedDate);

        // 3단계: 바뀐 상태를 이벤트로 알린다.
        OnRouletteChanged?.Invoke(_roulette);
        return true;
    }

    // 저장소에서 사용 횟수와 센 날짜를 불러와 룰렛 엔티티를 만든다. 날짜를 읽지 못하면 손상 상태로 만든다
    private Roulette LoadRoulette()
    {
        // 1단계: 저장된 사용 횟수와 센 날짜를 불러온다. 날짜를 읽지 못하면 손상으로 본다.
        int usedCount = _repository.LoadUsedCount();
        bool isUsedDateCorrupted = !_repository.TryLoadUsedDate(out DateTime? usedDate);
        if (isUsedDateCorrupted)
        {
            Debug.LogWarning("저장된 룰렛 사용 날짜를 날짜로 읽지 못했습니다. 오늘은 룰렛을 돌릴 수 없습니다.");
        }

        // 2단계: 저장된 상태로 룰렛 엔티티를 만든다. 표가 잘못됐으면 여기서 예외가 난다.
        DateTime today = _timeProvider.Today;
        return new Roulette(_rouletteTable.Slots, usedCount, usedDate, isUsedDateCorrupted, today);
    }
}
