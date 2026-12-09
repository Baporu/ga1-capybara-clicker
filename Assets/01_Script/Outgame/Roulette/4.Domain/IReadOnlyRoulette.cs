// 룰렛 상태를 읽기만 하는 약속. 상태를 바꾸는 메서드는 없다.
public interface IReadOnlyRoulette
{
    // slotIndex번 칸(0–5)의 보상
    Currency GetReward(int slotIndex);
}
