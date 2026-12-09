using System;

// 룰렛 상태를 읽기만 하는 약속. 상태를 바꾸는 메서드는 없다.
public interface IReadOnlyRoulette
{
    // 저장된 사용 횟수 (센 날짜 기준의 횟수)
    int UsedCount { get; }

    // 사용 횟수를 센 날짜. null이면 기록이 없다
    DateTime? UsedDate { get; }

    // slotIndex번 칸(0–5)의 보상
    Currency GetReward(int slotIndex);

    // today에 남은 횟수
    int GetRemainingCount(DateTime today);

    // today에 돌릴 수 있는지
    bool CanSpin(DateTime today);
}
