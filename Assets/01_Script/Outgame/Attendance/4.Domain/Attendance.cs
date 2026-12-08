using System;
using System.Collections.Generic;

// 7칸의 출석 보상 표와 지금 바퀴에서 받은 칸 수를 들고 있는 엔티티.
public class Attendance : IReadOnlyAttendance
{
    // 한 바퀴의 칸 수
    public const int DayCount = 7;

    // 1일차부터 7일차까지의 보상 표
    private readonly IReadOnlyList<AttendanceReward> _rewards;

    // 받은 칸 수. 0에서 시작한다
    private int _claimedCount;

    // 지금 바퀴에서 받은 칸 수
    public int ClaimedCount => _claimedCount;


    public Attendance(IReadOnlyList<AttendanceReward> rewards)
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

        // 3단계: 줄마다 줄이 있는지, 재화 종류가 맞는지, 수량이 0보다 큰 유한한 수인지 확인한다 (NaN·무한대도 막는다)
        for (int i = 0; i < rewards.Count; i++)
        {
            int day = i + 1;
            AttendanceReward reward = rewards[i];
            if (reward == null)
            {
                throw new ArgumentException($"{day}일차: 보상 줄이 null입니다.", nameof(rewards));
            }

            CurrencyType type = reward.Type;
            bool isDefined = Enum.IsDefined(typeof(CurrencyType), type);
            if (!isDefined || type == CurrencyType.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(rewards), $"{day}일차: 유효하지 않은 재화 종류입니다. 현재 값: {type}");
            }

            double amount = reward.Amount;
            if (!(amount > 0) || double.IsInfinity(amount))
            {
                throw new ArgumentOutOfRangeException(nameof(rewards), $"{day}일차: 보상 수량은 0보다 큰 유한한 수여야 합니다. 현재 값: {amount}");
            }
        }

        // 4단계: 검증을 통과한 보상 표를 저장한다
        _rewards = rewards;
    }

    // day일차(1~7)의 보상을 재화로 돌려준다
    public Currency GetReward(int day)
    {
        // 1단계: day가 1일차부터 한 바퀴의 칸 수 사이인지 확인한다
        if (day < 1 || day > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(day), $"일차는 1부터 {DayCount}까지여야 합니다. 현재 값: {day}");
        }

        // 2단계: day일차의 줄을 찾는다 (목록은 0부터 센다)
        AttendanceReward reward = _rewards[day - 1];

        // 3단계: 줄을 재화로 바꿔 돌려준다
        return new Currency(reward.Type, reward.Amount);
    }
}
