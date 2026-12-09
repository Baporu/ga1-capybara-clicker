using System;
using System.Collections.Generic;

// 6칸의 보상과 가중치를 들고 있고, 가중치대로 당첨 칸을 뽑는 엔티티.
public class Roulette : IReadOnlyRoulette
{
    // 룰렛의 칸 수
    public const int SlotCount = 6;

    // 보상 표 검증 예외에 적는 매개변수 이름 (생성자의 slots)
    private const string SlotsParamName = "slots";

    // 칸 번호 순서의 보상
    private readonly Currency[] _rewards = new Currency[SlotCount];

    // 칸 번호 순서의 가중치
    private readonly int[] _weights = new int[SlotCount];

    // 가중치의 합
    private readonly long _totalWeight;


    public Roulette(IReadOnlyList<RouletteSlot> slots)
    {
        // 1단계: 칸 목록이 있고 칸 수가 6인지 확인한다
        if (slots == null || slots.Count != SlotCount)
        {
            throw new ArgumentException("룰렛 보상 표는 정확히 6칸이어야 합니다.", SlotsParamName);
        }

        // 2단계: 칸마다 값을 검증해 보상과 가중치를 담고 가중치를 더한다
        long totalWeight = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            RouletteSlot slot = slots[i];
            if (slot == null)
            {
                throw new ArgumentException($"{i}번 칸이 비어 있습니다.", SlotsParamName);
            }

            if (slot.Amount < 1)
            {
                throw new ArgumentException($"{i}번 칸의 수량은 1 이상이어야 합니다.", SlotsParamName);
            }

            if (slot.Weight < 0)
            {
                throw new ArgumentException($"{i}번 칸의 가중치는 0 이상이어야 합니다.", SlotsParamName);
            }

            _rewards[i] = new Currency(slot.Type, slot.Amount);
            _weights[i] = slot.Weight;
            totalWeight += slot.Weight;
        }

        // 3단계: 가중치 합이 0이면 뽑을 칸이 없으므로 막는다
        if (totalWeight <= 0)
        {
            throw new ArgumentException("가중치의 합은 0보다 커야 합니다.", SlotsParamName);
        }

        _totalWeight = totalWeight;
    }

    // slotIndex번 칸(0–5)의 보상을 돌려준다
    public Currency GetReward(int slotIndex)
    {
        // 1단계: 칸 번호가 범위 안인지 확인한다
        if (slotIndex < 0 || slotIndex >= SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex), "칸 번호는 0부터 5 사이여야 합니다.");
        }

        // 2단계: 해당 칸의 보상을 돌려준다
        return _rewards[slotIndex];
    }

    // roll(0 이상 1 미만)로 가중치대로 당첨 칸을 뽑는다. 가중치 0인 칸은 뽑히지 않는다
    public RouletteSpinResult Pick(double roll)
    {
        // 1단계: roll이 0 이상 1 미만인지 확인한다
        if (double.IsNaN(roll) || roll < 0 || roll >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(roll), "roll은 0 이상 1 미만이어야 합니다.");
        }

        // 2단계: roll을 가중치 합 위의 위치로 바꾼다
        double target = roll * _totalWeight;

        // 3단계: 가중치를 앞 칸부터 누적해 위치가 처음 들어가는 칸을 고른다
        long cumulative = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            cumulative += _weights[i];
            if (target < cumulative)
            {
                return new RouletteSpinResult(i, _rewards[i]);
            }
        }

        // 4단계: 부동소수점 오차로 못 골랐으면 가중치가 있는 마지막 칸을 고른다
        int lastIndex = SlotCount - 1;
        while (_weights[lastIndex] == 0)
        {
            lastIndex--;
        }

        return new RouletteSpinResult(lastIndex, _rewards[lastIndex]);
    }
}
