using System;
using NUnit.Framework;

// 룰렛 회전 계획(RouletteSpinPlan)이 당첨 칸 중앙에 정확히 멈추는 각도와 등속·감속 구간을 계산하는지 확인하는 테스트.
public class RouletteSpinPlanTest
{
    // 계산 오차로 허용하는 각도(도)
    private const double Tolerance = 0.001;

    // 기본 회전 설정 (등속 1.5초, 감속 2.5초, 최소 1800°)
    private const double ConstantDuration = 1.5;
    private const double DecelerationDuration = 2.5;
    private const double MinTotalAngle = 1800;


    // 기본 설정으로 회전 계획을 만든다.
    private static RouletteSpinPlan CreatePlan(double startAngle, int slotIndex)
    {
        return RouletteSpinPlan.Create(startAngle, slotIndex, ConstantDuration, DecelerationDuration, MinTotalAngle);
    }

    // angle을 0 이상 360 미만으로 줄인다.
    private static double Wrap(double angle)
    {
        double wrapped = angle % 360.0;
        return wrapped < 0 ? wrapped + 360.0 : wrapped;
    }

    [Test]
    public void Create_시작_0도에서_0번_칸이면_총_회전량은_1830도다()
    {
        // Given: 시작 각도 0°
        // When: 0번 칸으로 계획하면
        RouletteSpinPlan plan = CreatePlan(0, 0);

        // Then: 총 회전량은 1830°다
        Assert.AreEqual(1830.0, plan.TotalAngle, Tolerance);
    }

    [Test]
    public void Create_시작_0도에서_1번_칸이면_총_회전량은_1890도이고_90도에_멈춘다()
    {
        // Given: 시작 각도 0°
        // When: 1번 칸으로 계획하면
        RouletteSpinPlan plan = CreatePlan(0, 1);

        // Then: 총 회전량은 1890°이고 (시작 + 총 회전량) mod 360이 90이다
        Assert.AreEqual(1890.0, plan.TotalAngle, Tolerance);
        Assert.AreEqual(90.0, Wrap(0 + plan.TotalAngle), Tolerance);
    }

    [Test]
    public void Create_시작_0도에서_4번_칸이면_총_회전량은_2070도이고_270도에_멈춘다()
    {
        // Given: 시작 각도 0°
        // When: 4번 칸으로 계획하면
        RouletteSpinPlan plan = CreatePlan(0, 4);

        // Then: 총 회전량은 2070°이고 (시작 + 총 회전량) mod 360이 270이다
        Assert.AreEqual(2070.0, plan.TotalAngle, Tolerance);
        Assert.AreEqual(270.0, Wrap(0 + plan.TotalAngle), Tolerance);
    }

    [Test]
    public void Create_시작_100도에서_2번_칸이면_총_회전량은_1850도이고_150도에_멈춘다()
    {
        // Given: 시작 각도 100°
        // When: 2번 칸으로 계획하면
        RouletteSpinPlan plan = CreatePlan(100, 2);

        // Then: 총 회전량은 1850°이고 (시작 + 총 회전량) mod 360이 150이다
        Assert.AreEqual(1850.0, plan.TotalAngle, Tolerance);
        Assert.AreEqual(150.0, Wrap(100 + plan.TotalAngle), Tolerance);
    }

    [Test]
    public void Create_같은_칸에_연속으로_멈춰도_5바퀴를_돈다()
    {
        // Given: 직전에 1번 칸에서 멈춰 시작 각도가 90°
        double startAngle = RouletteSpinPlan.GetStopAngle(1);

        // When: 다시 1번 칸으로 계획하면
        RouletteSpinPlan plan = CreatePlan(startAngle, 1);

        // Then: 총 회전량은 1800°다
        Assert.AreEqual(90.0, startAngle, Tolerance);
        Assert.AreEqual(1800.0, plan.TotalAngle, Tolerance);
    }

    [Test]
    public void Create_모든_시작_각도와_칸_조합에서_최소_회전_이상이고_칸_중앙에_멈춘다()
    {
        // Given: 여러 시작 각도와 6개 칸의 모든 조합
        for (double startAngle = 0; startAngle < 360; startAngle += 7)
        {
            for (int slotIndex = 0; slotIndex < Roulette.SlotCount; slotIndex++)
            {
                // When: 계획하면
                RouletteSpinPlan plan = CreatePlan(startAngle, slotIndex);

                // Then: 총 회전량은 1800° 이상 2160° 미만이고 멈춘 각도가 칸의 정지 각도와 같다
                Assert.GreaterOrEqual(plan.TotalAngle, 1800.0 - Tolerance);
                Assert.Less(plan.TotalAngle, 2160.0);
                double stopAngle = RouletteSpinPlan.GetStopAngle(slotIndex);
                double endAngle = Wrap(startAngle + plan.TotalAngle);
                double difference = Math.Abs(endAngle - stopAngle);
                bool isSame = difference < Tolerance || Math.Abs(difference - 360.0) < Tolerance;
                Assert.IsTrue(isSame, $"시작 {startAngle}°, 칸 {slotIndex}: 멈춘 각도 {endAngle}°, 정지 각도 {stopAngle}°");
            }
        }
    }

    [Test]
    public void GetStopAngle_칸마다_30에_60씩_더한_각도다()
    {
        // Given: 0번부터 5번 칸
        double[] expected = { 30, 90, 150, 210, 270, 330 };

        // When, Then: 정지 각도가 (30 + 60 × 칸 번호)와 같다
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i], RouletteSpinPlan.GetStopAngle(i), Tolerance);
        }
    }

    [Test]
    public void Create_구간을_나누면_각도의_합이_총량이고_등속_각도는_비율대로다()
    {
        // Given: 총 회전량 2070°인 계획 (시작 0°, 4번 칸)
        RouletteSpinPlan plan = CreatePlan(0, 4);

        // When: 등속 각도와 감속 각도를 보면
        double sum = plan.ConstantAngle + plan.DecelerationAngle;
        double expectedConstant = 2070.0 * 1.5 / 2.75;

        // Then: 합이 2070°이고 등속 각도는 약 1129.09°다
        Assert.AreEqual(2070.0, sum, Tolerance);
        Assert.AreEqual(expectedConstant, plan.ConstantAngle, Tolerance);
    }

    [Test]
    public void Create_등속_속도와_감속_시작_속도가_같다()
    {
        // Given: 어떤 회전 계획
        RouletteSpinPlan plan = CreatePlan(0, 4);

        // When: 등속 구간의 속도와 감속 시작 속도(감속 각도 × 2 ÷ 감속 시간)를 구하면
        double constantSpeed = plan.ConstantAngle / plan.ConstantDuration;
        double decelerationStartSpeed = plan.DecelerationAngle * 2 / plan.DecelerationDuration;

        // Then: 두 속도가 같다
        Assert.AreEqual(constantSpeed, decelerationStartSpeed, Tolerance);
    }

    [Test]
    public void Create_등속_시간이_0이하이면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RouletteSpinPlan.Create(0, 0, 0, DecelerationDuration, MinTotalAngle));
    }

    [Test]
    public void Create_감속_시간이_0이하이면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RouletteSpinPlan.Create(0, 0, ConstantDuration, 0, MinTotalAngle));
    }

    [Test]
    public void Create_최소_회전이_360도_미만이면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RouletteSpinPlan.Create(0, 0, ConstantDuration, DecelerationDuration, 359));
    }

    [TestCase(-1.0, 0)]
    [TestCase(360.0, 0)]
    [TestCase(0.0, -1)]
    [TestCase(0.0, 6)]
    public void Create_시작_각도나_칸_번호가_범위_밖이면_예외가_난다(double startAngle, int slotIndex)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreatePlan(startAngle, slotIndex));
    }
}
