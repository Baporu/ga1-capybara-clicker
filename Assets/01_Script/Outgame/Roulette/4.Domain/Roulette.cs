using System;
using System.Collections.Generic;

// 6칸의 보상과 가중치를 들고 있고, 가중치대로 당첨 칸을 뽑는 엔티티.
public class Roulette : IReadOnlyRoulette
{
    // 룰렛의 칸 수
    public const int SlotCount = 6;

    // 하루에 돌릴 수 있는 최대 횟수
    public const int DailyMaxCount = 3;

    // 보상 표 검증 예외에 적는 매개변수 이름 (생성자의 slots)
    private const string SlotsParamName = "slots";

    // 칸 번호 순서의 보상
    private readonly Currency[] _rewards = new Currency[SlotCount];

    // 칸 번호 순서의 가중치
    private readonly int[] _weights = new int[SlotCount];

    // 가중치의 합
    private readonly long _totalWeight;

    // 센 날짜(_usedDate)에 사용한 횟수
    private int _usedCount;

    // 사용 횟수를 센 날짜. null이면 기록이 없다
    private DateTime? _usedDate;

    // 저장된 사용 횟수
    public int UsedCount => _usedCount;

    // 사용 횟수를 센 날짜. null이면 기록이 없다
    public DateTime? UsedDate => _usedDate;


    // 보상 표만으로 처음 상태(사용 횟수 0, 기록 없음)의 룰렛을 만든다
    public Roulette(IReadOnlyList<RouletteSlot> slots)
        : this(slots, 0, null, false, default)
    {
    }

    // 저장된 사용 횟수, 센 날짜, 날짜 손상 여부로 룰렛을 만든다. 손상이면 today를 센 날짜로 하고 오늘 횟수를 모두 쓴 것으로 본다
    public Roulette(IReadOnlyList<RouletteSlot> slots, int usedCount, DateTime? usedDate, bool isUsedDateCorrupted, DateTime today)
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

        // 4단계: 사용 횟수가 범위 밖이거나 날짜가 손상됐으면 오늘 횟수를 모두 쓴 것으로 본다 (다음 날 자연히 돌아온다)
        bool isCountOutOfRange = usedCount < 0 || usedCount > DailyMaxCount;
        if (isUsedDateCorrupted || isCountOutOfRange)
        {
            _usedCount = DailyMaxCount;
            _usedDate = today.Date;
            return;
        }

        // 5단계: 정상이면 저장된 상태를 그대로 들고 있는다
        _usedCount = usedCount;
        _usedDate = usedDate;
    }

    // today에 남은 횟수를 돌려준다
    public int GetRemainingCount(DateTime today)
    {
        // 1단계: today 기준으로 이미 사용한 횟수를 구한다
        int usedCount = GetUsedCountOn(today);

        // 2단계: 하루 최대 횟수에서 뺀다
        return DailyMaxCount - usedCount;
    }

    // today에 돌릴 수 있는지 돌려준다
    public bool CanSpin(DateTime today)
    {
        // 남은 횟수가 있으면 돌릴 수 있다
        int remaining = GetRemainingCount(today);
        return remaining > 0;
    }

    // today에 돌릴 수 있으면 roll로 칸을 뽑아 result에 담고 사용 횟수와 센 날짜를 바꾼다
    public bool TrySpin(DateTime today, double roll, out RouletteSpinResult result)
    {
        // 1단계: 돌릴 수 없으면 아무것도 바꾸지 않고 실패한다
        if (!CanSpin(today))
        {
            result = default;
            return false;
        }

        // 2단계: 당첨 칸을 먼저 뽑는다 (roll이 잘못됐으면 여기서 예외가 나고 상태는 그대로다)
        result = Pick(roll);

        // 3단계: 오늘 사용 횟수를 1 늘린다
        int usedCount = GetUsedCountOn(today);
        _usedCount = usedCount + 1;

        // 4단계: 오늘이 센 날짜보다 뒤일 때만 센 날짜를 오늘로 바꾼다 (시계를 과거로 돌려도 날짜를 앞당기지 않는다)
        DateTime todayDate = today.Date;
        bool isLaterDay = _usedDate == null || todayDate > _usedDate.Value;
        if (isLaterDay)
        {
            _usedDate = todayDate;
        }

        return true;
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

    // today 기준으로 이미 사용한 횟수를 돌려준다. 오늘이 센 날짜보다 뒤면 0, 같거나 앞이면 저장된 횟수다
    private int GetUsedCountOn(DateTime today)
    {
        // 1단계: 센 날짜가 없으면 사용한 적이 없다
        if (_usedDate == null)
        {
            return 0;
        }

        // 2단계: 오늘이 센 날짜보다 뒤면 새 날이므로 0이다
        DateTime todayDate = today.Date;
        if (todayDate > _usedDate.Value)
        {
            return 0;
        }

        // 3단계: 같은 날이거나 시계가 과거면 저장된 횟수를 그대로 쓴다
        return _usedCount;
    }
}
