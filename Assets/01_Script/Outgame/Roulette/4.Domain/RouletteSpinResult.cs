using System;

// 룰렛을 한 번 돌린 결과(당첨 칸 번호와 보상)를 묶는 불변 값 객체.
public readonly struct RouletteSpinResult : IEquatable<RouletteSpinResult>
{
    // 당첨 칸 번호 (0부터 시계 방향)
    public int SlotIndex { get; }

    // 당첨 칸의 보상
    public Currency Reward { get; }


    public RouletteSpinResult(int slotIndex, Currency reward)
    {
        // 1단계: 칸 번호가 0부터 칸 수 사이인지 확인한다
        if (slotIndex < 0 || slotIndex >= Roulette.SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex), "칸 번호는 0부터 5 사이여야 합니다.");
        }

        // 2단계: 검증을 통과한 값을 저장한다
        SlotIndex = slotIndex;
        Reward = reward;
    }

    public bool Equals(RouletteSpinResult other)
    {
        return SlotIndex == other.SlotIndex && Reward == other.Reward;
    }

    public override bool Equals(object obj)
    {
        return obj is RouletteSpinResult other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(SlotIndex, Reward);
    }
}
