using System;

// 출석 상태를 읽기만 하는 약속. 상태를 바꾸는 메서드는 없다.
public interface IReadOnlyAttendance
{
    // 지금 바퀴에서 받은 칸 수 (0~7)
    int ClaimedCount { get; }

    // 마지막 수령일. null이면 수령 기록이 없다
    DateTime? LastClaimDate { get; }

    // day일차(1~7)의 보상
    Currency GetReward(int day);

    // today에 수령할 수 있는지
    bool CanClaim(DateTime today);

    // today 기준으로 day일차(1~7)가 받은 칸인지
    bool IsDayClaimed(int day, DateTime today);

    // today 기준으로 강조할 칸(이번에 받을 칸)
    int? GetHighlightedDay(DateTime today);
}
