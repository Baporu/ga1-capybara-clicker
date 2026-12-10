using System;

// 룰렛 한 번의 회전 계획(총 회전량과 등속·감속 구간의 각도·시간)을 담은 불변 값 객체. 각도는 시계 방향으로 돈 양(도)이다.
public readonly struct RouletteSpinPlan
{
    // 한 바퀴의 각도
    private const double FullTurn = 360.0;

    // 한 칸이 차지하는 각도
    private const double SlotAngle = FullTurn / Roulette.SlotCount;

    // 휠 0°에서 0번 칸 중앙이 핀에서 반시계 방향으로 떨어진 각도 (프리팹 배치: 위쪽 기준 -30°)
    private const double FirstSlotOffset = SlotAngle / 2;

    // 총 회전량 (최소 회전량 이상)
    public double TotalAngle { get; }

    // 등속 구간에서 도는 각도
    public double ConstantAngle { get; }

    // 감속 구간에서 도는 각도
    public double DecelerationAngle { get; }

    // 등속 구간의 시간(초)
    public double ConstantDuration { get; }

    // 감속 구간의 시간(초)
    public double DecelerationDuration { get; }


    private RouletteSpinPlan(double totalAngle, double constantAngle, double decelerationAngle, double constantDuration, double decelerationDuration)
    {
        // 계산이 끝난 값을 그대로 저장한다
        TotalAngle = totalAngle;
        ConstantAngle = constantAngle;
        DecelerationAngle = decelerationAngle;
        ConstantDuration = constantDuration;
        DecelerationDuration = decelerationDuration;
    }

    // slotIndex번 칸이 핀 아래에 멈추는 휠 각도(0 이상 360 미만)를 돌려준다
    public static double GetStopAngle(int slotIndex)
    {
        // 1단계: 칸 번호가 0부터 칸 수 사이인지 확인한다
        if (slotIndex < 0 || slotIndex >= Roulette.SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex), "칸 번호는 0부터 5 사이여야 합니다.");
        }

        // 2단계: 칸 중앙이 핀에 오도록 시계 방향으로 돌려야 하는 각도를 구한다
        double angle = FirstSlotOffset + (SlotAngle * slotIndex);
        return angle % FullTurn;
    }

    // startAngle에서 출발해 slotIndex번 칸 중앙에 멈추는 회전 계획을 만든다
    public static RouletteSpinPlan Create(double startAngle, int slotIndex, double constantDuration, double decelerationDuration, double minTotalAngle)
    {
        // 1단계: 시작 각도가 0 이상 360 미만인지 확인한다
        if (double.IsNaN(startAngle) || startAngle < 0 || startAngle >= FullTurn)
        {
            throw new ArgumentOutOfRangeException(nameof(startAngle), "시작 각도는 0 이상 360 미만이어야 합니다.");
        }

        // 2단계: 시간이 0보다 크고 유한한지 확인한다
        bool isConstantValid = constantDuration > 0 && !double.IsInfinity(constantDuration);
        bool isDecelerationValid = decelerationDuration > 0 && !double.IsInfinity(decelerationDuration);
        if (!isConstantValid)
        {
            throw new ArgumentOutOfRangeException(nameof(constantDuration), "등속 시간은 0보다 커야 합니다.");
        }

        if (!isDecelerationValid)
        {
            throw new ArgumentOutOfRangeException(nameof(decelerationDuration), "감속 시간은 0보다 커야 합니다.");
        }

        // 3단계: 최소 회전량이 한 바퀴 이상인지 확인한다
        if (double.IsNaN(minTotalAngle) || double.IsInfinity(minTotalAngle) || minTotalAngle < FullTurn)
        {
            throw new ArgumentOutOfRangeException(nameof(minTotalAngle), "최소 회전량은 360 이상이어야 합니다.");
        }

        // 4단계: 멈출 각도까지 시계 방향으로 더 돌아야 하는 각도(0 이상 360 미만)를 구한다
        double stopAngle = GetStopAngle(slotIndex);
        double need = (stopAngle - startAngle) % FullTurn;
        if (need < 0)
        {
            need += FullTurn;
        }

        // 5단계: 최소 회전량 이상이 되도록 바퀴 수를 더해 총 회전량을 구한다
        double extraTurns = Math.Ceiling((minTotalAngle - need) / FullTurn);
        double totalAngle = need + (FullTurn * extraTurns);

        // 6단계: 속도가 끊기지 않게 등속 구간과 감속 구간(속도가 0까지 일정하게 줄어드는 구간)으로 각도를 나눈다
        double decelerationWeight = decelerationDuration / 2;
        double constantAngle = totalAngle * constantDuration / (constantDuration + decelerationWeight);
        double decelerationAngle = totalAngle - constantAngle;

        return new RouletteSpinPlan(totalAngle, constantAngle, decelerationAngle, constantDuration, decelerationDuration);
    }
}
