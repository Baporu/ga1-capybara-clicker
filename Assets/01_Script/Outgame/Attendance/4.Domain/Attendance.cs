using System;
using System.Collections.Generic;

// 7칸의 출석 보상 표와 지금 바퀴에서 받은 칸 수를 들고 있는 엔티티.
public class Attendance : IReadOnlyAttendance
{
    // 한 바퀴의 칸 수
    public const int DayCount = 7;

    // 보상 표 검증 예외에 적는 매개변수 이름 (생성자의 rewards)
    private const string RewardsParamName = "rewards";

    // 1일차부터 7일차까지의 보상 표
    private readonly IReadOnlyList<IAttendanceReward> _rewards;

    // 받은 칸 수. 0에서 시작한다
    private int _claimedCount;

    // 마지막 수령일. null이면 수령 기록이 없다
    private DateTime? _lastClaimDate;

    // 저장된 마지막 수령일을 날짜로 읽지 못했는지 여부. true이면 수령할 수 없다
    private readonly bool _isLastClaimDateCorrupted;

    // 지금 바퀴에서 받은 칸 수
    public int ClaimedCount => _claimedCount;

    // 마지막 수령일. null이면 수령 기록이 없다
    public DateTime? LastClaimDate => _lastClaimDate;


    // 보상 표만으로 처음 상태(받은 칸 수 0, 수령 기록 없음)의 출석을 만든다
    public Attendance(IReadOnlyList<IAttendanceReward> rewards)
        : this(rewards, 0, null, false)
    {
    }

    // 저장된 받은 칸 수, 마지막 수령일, 날짜 손상 여부로 출석을 만든다
    public Attendance(IReadOnlyList<IAttendanceReward> rewards, int claimedCount, DateTime? lastClaimDate, bool isLastClaimDateCorrupted)
    {
        // 1단계: 보상 표가 규칙에 맞는지 확인한다
        ValidateRewards(rewards);

        // 2단계: 받은 칸 수가 0부터 한 바퀴의 칸 수 사이인지 확인한다 (범위 보정은 저장소가 먼저 한다)
        ValidateClaimedCount(claimedCount);

        // 3단계: 검증을 통과한 보상 표와 저장된 상태를 들고 있는다
        _rewards = rewards;
        _claimedCount = claimedCount;
        _lastClaimDate = lastClaimDate;
        _isLastClaimDateCorrupted = isLastClaimDateCorrupted;
    }

    // day일차(1~7)의 보상을 재화로 돌려준다
    public Currency GetReward(int day)
    {
        // 1단계: day가 1일차부터 한 바퀴의 칸 수 사이인지 확인한다
        ValidateDay(day);

        // 2단계: day일차의 줄을 찾는다 (목록은 0부터 센다)
        IAttendanceReward reward = _rewards[day - 1];

        // 3단계: 줄을 재화로 바꿔 돌려준다
        return new Currency(reward.Type, reward.Amount);
    }

    // today에 수령할 수 있는지 돌려준다
    public bool CanClaim(DateTime today)
    {
        // 1단계: 마지막 수령일이 손상되었으면 어떤 날짜든 받을 수 없다 (lastClaimDate는 보지 않는다)
        if (_isLastClaimDateCorrupted)
        {
            return false;
        }

        // 2단계: 수령 기록이 없으면 받을 수 있다
        if (_lastClaimDate == null)
        {
            return true;
        }

        // 3단계: 시각을 버리고 달력 날짜만 남긴다
        DateTime todayDate = today.Date;

        // 4단계: 마지막 수령일보다 뒤의 날짜일 때만 받을 수 있다 (같은 날, 과거 날짜는 막는다)
        return todayDate > _lastClaimDate.Value;
    }

    // today에 수령할 수 있으면 이번 칸의 보상을 reward에 담고 받은 칸 수와 마지막 수령일을 바꾼다
    public bool TryClaim(DateTime today, out Currency reward)
    {
        // 1단계: 수령할 수 없으면 아무것도 바꾸지 않고 실패한다
        if (!CanClaim(today))
        {
            reward = default;
            return false;
        }

        // 2단계: 7칸을 모두 받았으면 새 바퀴로 보고 받은 칸 수를 0부터 다시 센다
        if (_claimedCount == DayCount)
        {
            _claimedCount = 0;
        }

        // 3단계: 이번에 받을 칸(받은 칸 수 + 1일차)의 보상을 담는다
        int day = _claimedCount + 1;
        reward = GetReward(day);

        // 4단계: 받은 칸 수를 늘리고 마지막 수령일을 오늘의 날짜로 바꾼다
        _claimedCount = day;
        _lastClaimDate = today.Date;
        return true;
    }

    // today 기준으로 day일차(1~7)가 받은 칸인지 돌려준다
    public bool IsDayClaimed(int day, DateTime today)
    {
        // 1단계: day가 1일차부터 한 바퀴의 칸 수 사이인지 확인한다
        ValidateDay(day);

        // 2단계: 새 바퀴로 보는 날이면 받은 칸이 없다
        if (IsNewRound(today))
        {
            return false;
        }

        // 3단계: 받은 칸 수 안의 일차이면 받은 칸이다
        return day <= _claimedCount;
    }

    // today 기준으로 강조할 칸(이번에 받을 칸)을 돌려준다
    public int? GetHighlightedDay(DateTime today)
    {
        // 1단계: 새 바퀴로 보는 날이면 새 바퀴의 1일차를 강조한다
        if (IsNewRound(today))
        {
            return 1;
        }

        // 2단계: 7칸을 모두 받았는데 새 바퀴가 아니면 강조할 칸이 없다 (7일차를 받은 날, 과거 날짜, 날짜 손상)
        if (_claimedCount == DayCount)
        {
            return null;
        }

        // 3단계: 다음에 받을 칸(받은 칸 수 + 1일차)을 강조한다
        return _claimedCount + 1;
    }

    // 7칸을 모두 받았고 today에 수령할 수 있어 새 바퀴로 보는지 돌려준다
    private bool IsNewRound(DateTime today)
    {
        // 1단계: 7칸을 모두 받지 않았으면 새 바퀴가 아니다
        if (_claimedCount != DayCount)
        {
            return false;
        }

        // 2단계: 오늘 수령할 수 있을 때만 새 바퀴로 본다
        return CanClaim(today);
    }

    // day가 1일차부터 한 바퀴의 칸 수 사이가 아니면 ArgumentOutOfRangeException을 던진다
    private static void ValidateDay(int day)
    {
        // 1단계: 범위 밖의 일차를 막는다
        if (day < 1 || day > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(day), $"일차는 1부터 {DayCount}까지여야 합니다. 현재 값: {day}");
        }
    }

    // claimedCount가 0부터 한 바퀴의 칸 수 사이가 아니면 ArgumentOutOfRangeException을 던진다
    private static void ValidateClaimedCount(int claimedCount)
    {
        // 1단계: 범위 밖의 받은 칸 수를 막는다
        if (claimedCount < 0 || claimedCount > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(claimedCount), $"받은 칸 수는 0부터 {DayCount}까지여야 합니다. 현재 값: {claimedCount}");
        }
    }

    // 보상 표가 한 바퀴의 칸 수만큼 있고 줄마다 값이 맞는지 확인한다
    private static void ValidateRewards(IReadOnlyList<IAttendanceReward> rewards)
    {
        // 1단계: 보상 표 자체가 있는지 확인한다
        if (rewards == null)
        {
            throw new ArgumentNullException(nameof(rewards), "출석 보상 표가 null입니다.");
        }

        // 2단계: 줄 수가 한 바퀴의 칸 수와 같은지 확인한다
        if (rewards.Count != DayCount)
        {
            throw new ArgumentException($"출석 보상 표는 {DayCount}줄이어야 합니다. 현재 줄 수: {rewards.Count}", nameof(rewards));
        }

        // 3단계: 1일차부터 줄마다 값이 맞는지 확인한다
        for (int i = 0; i < rewards.Count; i++)
        {
            int day = i + 1;
            IAttendanceReward reward = rewards[i];
            ValidateReward(day, reward);
        }
    }

    // day일차 줄 하나가 있는지, 재화 종류가 맞는지, 수량이 0보다 큰 유한한 수인지 확인한다 (NaN·무한대도 막는다)
    private static void ValidateReward(int day, IAttendanceReward reward)
    {
        // 1단계: 줄 자체가 있는지 확인한다. 예외의 매개변수 이름은 생성자의 rewards로 적는다
        if (reward == null)
        {
            throw new ArgumentException($"{day}일차: 보상 줄이 null입니다.", RewardsParamName);
        }

        // 2단계: 재화 종류가 정의된 값이고 개수 표시용 Count가 아닌지 확인한다
        CurrencyType type = reward.Type;
        bool isDefined = Enum.IsDefined(typeof(CurrencyType), type);
        if (!isDefined || type == CurrencyType.Count)
        {
            throw new ArgumentOutOfRangeException(RewardsParamName, $"{day}일차: 유효하지 않은 재화 종류입니다. 현재 값: {type}");
        }

        // 3단계: 수량이 0보다 큰 유한한 수인지 확인한다 (NaN은 비교가 모두 거짓이라 !(amount > 0)에서 걸린다)
        double amount = reward.Amount;
        if (!(amount > 0) || double.IsInfinity(amount))
        {
            throw new ArgumentOutOfRangeException(RewardsParamName, $"{day}일차: 보상 수량은 0보다 큰 유한한 수여야 합니다. 현재 값: {amount}");
        }
    }
}
