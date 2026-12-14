using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// 저장된 출석 상태와 보상 표로 Attendance를 만들고 조회·수령·저장을 맡는 싱글톤 클래스. UI를 모른다.
// 보상 표는 서버에서 먼저 받고, 실패하면 인스펙터의 SO 표를 쓴다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";
    private const string RewardTableUrl = "http://localhost:8000/tables/attendance_reward";

    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 출석 상태를 불러오고 저장하는 저장소
    private IAttendanceRepository _repository;

    // 출석 상태 엔티티. 보상 표를 받기 전에는 null이다
    private Attendance _attendance;

    // 오늘 날짜를 알려 주는 시간 공급자
    private ITimeProvider _timeProvider;

    // 먼저 시도하는 보상 표 공급자(서버)
    private IAttendanceRewardTableProvider _primaryProvider;

    // 먼저 시도한 공급자가 실패하면 쓰는 보상 표 공급자(SO)
    private IAttendanceRewardTableProvider _fallbackProvider;

    // 출석 상태를 만들어 조회할 수 있는지 여부
    public bool IsLoaded => _attendance != null;

    // 보상 표를 받아 출석 상태를 처음 만든 때 한 번 지금 출석 상태를 담아 낸다
    public event Action<IReadOnlyAttendance> OnAttendanceLoaded;

    // 수령에 성공할 때와 앱이 포커스를 다시 얻을 때 지금 출석 상태를 담아 낸다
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

        // 2단계: 폴백으로 쓸 보상 표(SO)가 연결됐는지 확인한다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("AttendanceManager에 AttendanceRewardTableSO가 연결되지 않았습니다.");
        }

        // 3단계: 이메일을 넘겨 저장소를 만든다.
        _repository = new PlayerPrefsAttendanceRepository(email);

        // 4단계: 오늘 날짜는 시스템 시계에서 얻는다.
        _timeProvider = new SystemTimeProvider();

        // 5단계: 보상 표 공급자를 서버(먼저)와 SO(폴백)로 만든다.
        _primaryProvider = new ServerAttendanceRewardTableProvider(RewardTableUrl);
        _fallbackProvider = new AssetAttendanceRewardTableProvider(_rewardTable);

        // 6단계: 보상 표를 받아 출석 엔티티를 만든다. 기다리는 동안 Awake는 끝낸다.
        InitializeAttendanceAsync();
    }

    // 출석 상태를 읽기 전용으로 돌려준다. 아직 만들지 못했으면 null이다
    public IReadOnlyAttendance Get()
    {
        // 출석 상태를 읽기 전용으로 돌려준다.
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

    // 오늘 수령할 수 있는지 돌려준다. 아직 만들지 못했으면 false다
    public bool CanClaim()
    {
        // 1단계: 출석 상태가 없으면 받을 수 없다.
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
        // 1단계: 출석 상태가 없으면 아무것도 바꾸지 않고 실패한다.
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

    // day일차가 받은 칸인지 돌려준다. 아직 만들지 못했으면 false다
    public bool IsDayClaimed(int day)
    {
        // 1단계: 출석 상태가 없으면 받은 칸이 없다.
        if (_attendance == null)
        {
            return false;
        }

        // 2단계: 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.IsDayClaimed(day, today);
    }

    // 강조할 칸의 일차를 돌려준다. 아직 만들지 못했으면 null이다
    public int? GetHighlightedDay()
    {
        // 1단계: 출석 상태가 없으면 강조할 칸이 없다.
        if (_attendance == null)
        {
            return null;
        }

        // 2단계: 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.GetHighlightedDay(today);
    }

    // 보상 표를 받아 출석 엔티티를 만들고 불러왔다고 알린다
    private async void InitializeAttendanceAsync()
    {
        // 1단계: 보상 표를 받아 출석 엔티티를 만든다. 서버가 실패하면 SO 표로 만든다.
        Attendance attendance = await LoadAttendanceAsync();

        // 2단계: 기다리는 동안 매니저가 파괴됐으면 아무것도 하지 않는다.
        if (this == null)
        {
            return;
        }

        // 3단계: 만든 출석 엔티티를 들고 불러왔다고 알린다.
        _attendance = attendance;
        OnAttendanceLoaded?.Invoke(_attendance);
    }

    // 저장된 상태와 보상 표로 출석 엔티티를 만든다. 서버 표가 실패하거나 잘못됐으면 SO 표를 쓴다
    private async Task<Attendance> LoadAttendanceAsync()
    {
        // 1단계: 저장된 받은 칸 수와 마지막 수령일을 불러온다. 날짜를 읽지 못하면 손상으로 본다.
        int claimedCount = _repository.LoadClaimedCount();
        bool isLastClaimDateCorrupted = !_repository.TryLoadLastClaimDate(out DateTime? lastClaimDate);
        if (isLastClaimDateCorrupted)
        {
            Debug.LogWarning("저장된 출석 마지막 수령일을 날짜로 읽지 못했습니다. 오늘은 출석 보상을 받을 수 없습니다.");
        }

        // 2단계: 서버 표로 출석 엔티티를 만들어 본다. 요청이 실패하거나 표가 잘못됐으면 예외가 난다.
        try
        {
            IAttendanceRewardTable serverTable = await _primaryProvider.LoadAsync();
            IReadOnlyList<IAttendanceReward> serverRewards = serverTable.Rewards;
            return new Attendance(serverRewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"서버 출석 보상 표를 쓰지 못해 SO 표로 대신합니다: {exception.Message}");
        }

        // 3단계: SO 표로 출석 엔티티를 만든다. 이 표가 잘못됐으면 여기서 예외가 난다.
        IAttendanceRewardTable fallbackTable = await _fallbackProvider.LoadAsync();
        IReadOnlyList<IAttendanceReward> fallbackRewards = fallbackTable.Rewards;
        return new Attendance(fallbackRewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted);
    }
}
