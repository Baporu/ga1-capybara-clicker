using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 저장된 출석 상태와 보상 표로 Attendance를 만들고 조회·수령·저장을 맡는 싱글톤 클래스. UI를 모른다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";

    // 보상 CSV를 내려받을 서버 주소
    [SerializeField] private string _rewardCsvUrl;

    // 서버에서 보상 표를 받지 못했을 때 쓰는 대체 보상 표 (연결하지 않아도 된다)
    [SerializeField] private AttendanceRewardTableSO _fallbackRewardTable;

    // 출석 상태를 불러오고 저장하는 저장소
    private IAttendanceRepository _repository;

    // 출석 보상 표를 불러오는 저장소
    private IAttendanceRewardRepository _rewardRepository;

    // 출석 상태 엔티티. 보상 표를 불러오기 전에는 null이다
    private Attendance _attendance;

    // 오늘 날짜를 알려 주는 시간 공급자
    private ITimeProvider _timeProvider;

    // 출석 상태를 만들었는지 여부. false이면 Get()은 null이다
    public bool IsLoaded => _attendance != null;

    // 출석 상태를 처음 만들 때, 수령에 성공할 때, 앱이 포커스를 다시 얻을 때 지금 출석 상태를 담아 낸다
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;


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

        // 2단계: 이메일을 넘겨 출석 상태 저장소를 만들고, 보상 표는 서버에서 받는 저장소를 만든다.
        _repository = new PlayerPrefsAttendanceRepository(email);
        _rewardRepository = new ServerAttendanceRewardRepository(_rewardCsvUrl);

        // 3단계: 오늘 날짜는 시스템 시계에서 얻는다.
        _timeProvider = new SystemTimeProvider();
    }

    private void Start()
    {
        // 저장소를 만들지 못했으면(로그인 정보 없음) 불러오지 않는다.
        if (_rewardRepository == null)
        {
            return;
        }

        // 보상 표 불러오기를 시작한다.
        StartCoroutine(LoadRoutine());
    }

    // 출석 상태를 읽기 전용으로 돌려준다
    public IReadOnlyAttendance Get()
    {
        // 출석 상태를 읽기 전용으로 돌려준다. 아직 불러오지 못했으면 null이다.
        return _attendance;
    }

    // 앱이 포커스를 다시 얻으면 화면이 오늘 날짜로 다시 그리도록 출석 상태를 한 번 낸다
    private void OnApplicationFocus(bool hasFocus)
    {
        // 1단계: 포커스를 잃었거나 출석 상태를 만들지 못했으면 아무것도 하지 않는다.
        if (!hasFocus || _attendance == null)
        {
            return;
        }

        // 2단계: 지금 출석 상태를 이벤트로 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
    }

    // 오늘 수령할 수 있는지 돌려준다
    public bool CanClaim()
    {
        // 1단계: 출석 상태를 아직 만들지 못했으면 받을 수 없다.
        if (_attendance == null)
        {
            return false;
        }

        // 2단계: 오늘 날짜를 엔티티에 넘겨 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.CanClaim(today);
    }

    // 오늘 보상을 수령한다. 실패하면 reward는 default이고 이벤트를 내지 않는다
    public bool TryClaim(out Currency reward)
    {
        // 1단계: 출석 상태를 아직 만들지 못했으면 실패한다.
        if (_attendance == null)
        {
            reward = default;
            return false;
        }

        // 2단계: 오늘 날짜로 엔티티에 수령을 맡긴다.
        DateTime today = _timeProvider.Today;
        if (!_attendance.TryClaim(today, out reward))
        {
            return false;
        }

        // 3단계: 받은 칸 수와 마지막 수령일을 함께 저장한다.
        int claimedCount = _attendance.ClaimedCount;
        DateTime lastClaimDate = _attendance.LastClaimDate.Value;
        _repository.Save(claimedCount, lastClaimDate);

        // 4단계: 바뀐 상태를 이벤트로 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
        return true;
    }

    // day일차가 받은 칸인지 돌려준다
    public bool IsDayClaimed(int day)
    {
        // 1단계: 출석 상태를 아직 만들지 못했으면 받은 칸이 없다.
        if (_attendance == null)
        {
            return false;
        }

        // 2단계: 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.IsDayClaimed(day, today);
    }

    // 강조할 칸의 일차를 돌려준다
    public int? GetHighlightedDay()
    {
        // 1단계: 출석 상태를 아직 만들지 못했으면 강조할 칸이 없다.
        if (_attendance == null)
        {
            return null;
        }

        // 2단계: 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.GetHighlightedDay(today);
    }

    // 서버에서 보상 표를 받아 출석 상태를 만든다. 받지 못하면 대체 보상 표를 쓴다
    private IEnumerator LoadRoutine()
    {
        // 1단계: 서버에서 보상 표를 받는다. 실패하면 rewards는 null이다.
        IReadOnlyList<AttendanceReward> rewards = null;
        yield return _rewardRepository.Load(loaded => rewards = loaded);

        // 2단계: 받은 보상 표로 출석 상태를 만들어 본다. 표가 규칙에 맞지 않으면 실패로 본다.
        Attendance attendance = TryCreateAttendance(rewards);

        // 3단계: 실패했으면 대체 보상 표로 다시 만든다.
        if (attendance == null && _fallbackRewardTable != null)
        {
            Debug.LogWarning("서버 보상 표를 쓸 수 없어 대체 보상 표(SO)를 사용합니다.");
            IReadOnlyList<AttendanceReward> fallbackRewards = _fallbackRewardTable.Rewards;
            attendance = TryCreateAttendance(fallbackRewards);
        }

        // 4단계: 끝내 만들지 못했으면 출석 기능을 쓸 수 없다.
        if (attendance == null)
        {
            Debug.LogError("출석 보상 표를 얻지 못해 출석을 사용할 수 없습니다.");
            yield break;
        }

        // 5단계: 만든 출석 상태를 들고 처음 상태를 이벤트로 알린다.
        _attendance = attendance;
        OnAttendanceChanged?.Invoke(_attendance);
    }

    // 보상 표로 저장된 상태를 불러와 출석 엔티티를 만든다. 보상 표가 없거나 잘못됐으면 null을 돌려준다
    private Attendance TryCreateAttendance(IReadOnlyList<AttendanceReward> rewards)
    {
        // 1단계: 보상 표가 없으면 만들 수 없다.
        if (rewards == null)
        {
            return null;
        }

        // 2단계: 저장된 받은 칸 수와 마지막 수령일을 불러온다. 날짜를 읽지 못하면 손상으로 본다.
        int claimedCount = _repository.LoadClaimedCount();
        bool isLastClaimDateCorrupted = !_repository.TryLoadLastClaimDate(out DateTime? lastClaimDate);
        if (isLastClaimDateCorrupted)
        {
            Debug.LogWarning("저장된 출석 마지막 수령일을 날짜로 읽지 못했습니다. 오늘은 출석 보상을 받을 수 없습니다.");
        }

        // 3단계: 저장된 상태로 출석 엔티티를 만든다. 표가 규칙에 맞지 않으면 예외가 나므로 잡아서 null로 돌려준다.
        try
        {
            return new Attendance(rewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted);
        }
        catch (ArgumentException exception)
        {
            Debug.LogWarning($"출석 보상 표가 규칙에 맞지 않습니다: {exception.Message}");
            return null;
        }
    }
}
