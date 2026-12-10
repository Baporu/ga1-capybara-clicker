using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 룰렛(Roulette) 엔티티가 보상 표를 검증하고 가중치대로 칸을 뽑는지 확인하는 테스트.
public class RouletteTest
{
    // 기본 보상 표(테스트 값)의 수량 (0번 칸부터 5번 칸까지)
    private static readonly double[] DefaultAmounts = { 1, 1, 3, 5, 20, 50 };


    // 기획 값 필드가 비공개라서 JSON으로 채운 RouletteSlot을 만든다.
    private static RouletteSlot CreateSlot(CurrencyType type, double amount, int weight)
    {
        // 1단계: 재화 종류는 숫자로, 수량은 문화권에 흔들리지 않는 글자로 바꾼다.
        int typeValue = (int)type;
        string amountText = amount.ToString("R", CultureInfo.InvariantCulture);

        // 2단계: JSON 글자를 만든다.
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_type\":{0},\"_amount\":{1},\"_weight\":{2}}}",
            typeValue,
            amountText,
            weight);

        // 3단계: JSON에서 기획 값을 만들어 돌려준다.
        return JsonUtility.FromJson<RouletteSlot>(json);
    }

    // 기본 수량의 젬 칸을 count개 만든다. 가중치는 weights로 정하고, 없으면 모두 1이다.
    private static List<RouletteSlot> CreateSlots(int count, params int[] weights)
    {
        List<RouletteSlot> slots = new List<RouletteSlot>();
        for (int i = 0; i < count; i++)
        {
            // 칸 순서대로 기본 수량과 가중치로 칸을 더한다.
            int weight = weights.Length > i ? weights[i] : 1;
            double amount = DefaultAmounts[i % DefaultAmounts.Length];
            RouletteSlot slot = CreateSlot(CurrencyType.Gem, amount, weight);
            slots.Add(slot);
        }

        return slots;
    }

    // 가중치로 6칸 룰렛을 만든다.
    private static Roulette CreateRoulette(params int[] weights)
    {
        List<RouletteSlot> slots = CreateSlots(Roulette.SlotCount, weights);
        return new Roulette(slots);
    }

    [Test]
    public void Pick_가중치가_같고_roll이_0이면_0번_칸이_뽑힌다()
    {
        // Given: 가중치가 전부 1인 룰렛
        Roulette roulette = CreateRoulette();

        // When: roll이 0이면
        RouletteSpinResult result = roulette.Pick(0);

        // Then: 0번 칸이 뽑힌다
        Assert.AreEqual(0, result.SlotIndex);
    }

    [Test]
    public void Pick_가중치가_같고_roll이_절반이면_3번_칸이_뽑힌다()
    {
        // Given: 가중치가 전부 1인 룰렛
        Roulette roulette = CreateRoulette();

        // When: roll이 0.5이면
        RouletteSpinResult result = roulette.Pick(0.5);

        // Then: 3번 칸이 뽑힌다
        Assert.AreEqual(3, result.SlotIndex);
    }

    [Test]
    public void Pick_가중치가_같고_roll이_0_999이면_5번_칸이_뽑힌다()
    {
        // Given: 가중치가 전부 1인 룰렛
        Roulette roulette = CreateRoulette();

        // When: roll이 0.999이면
        RouletteSpinResult result = roulette.Pick(0.999);

        // Then: 5번 칸이 뽑힌다
        Assert.AreEqual(5, result.SlotIndex);
    }

    [Test]
    public void Pick_가중치가_0인_칸은_뽑히지_않는다()
    {
        // Given: 0번 칸의 가중치가 0인 룰렛
        Roulette roulette = CreateRoulette(0, 1, 1, 1, 1, 1);

        // When: roll이 0이면
        RouletteSpinResult first = roulette.Pick(0);

        // Then: 1번 칸이 뽑힌다
        Assert.AreEqual(1, first.SlotIndex);

        // When: roll을 0부터 1 직전까지 촘촘히 바꿔 뽑으면
        for (int i = 0; i < 1000; i++)
        {
            double roll = i / 1000.0;
            RouletteSpinResult result = roulette.Pick(roll);

            // Then: 0번 칸은 한 번도 뽑히지 않는다
            Assert.AreNotEqual(0, result.SlotIndex);
        }
    }

    [Test]
    public void Pick_가중치가_1대3이면_roll_경계에서_칸이_바뀐다()
    {
        // Given: 가중치가 1 / 3 / 0 / 0 / 0 / 0인 룰렛
        Roulette roulette = CreateRoulette(1, 3, 0, 0, 0, 0);

        // When: roll이 0.24와 0.25이면
        RouletteSpinResult before = roulette.Pick(0.24);
        RouletteSpinResult after = roulette.Pick(0.25);

        // Then: 0.24는 0번 칸, 0.25는 1번 칸이 뽑힌다
        Assert.AreEqual(0, before.SlotIndex);
        Assert.AreEqual(1, after.SlotIndex);
    }

    [Test]
    public void Pick_뽑힌_칸의_번호와_보상이_결과에_담긴다()
    {
        // Given: 2번 칸이 젬 3인 룰렛 (가중치 0 0 1 0 0 0이라 항상 2번 칸이 뽑힌다)
        Roulette roulette = CreateRoulette(0, 0, 1, 0, 0, 0);

        // When: 뽑으면
        RouletteSpinResult result = roulette.Pick(0.5);

        // Then: 칸 번호는 2이고 보상은 젬 3이다
        Assert.AreEqual(2, result.SlotIndex);
        Assert.AreEqual(new Currency(CurrencyType.Gem, 3), result.Reward);
    }

    [Test]
    public void 생성자_칸이_5개이면_예외가_난다()
    {
        // Given: 칸이 5개인 표
        List<RouletteSlot> slots = CreateSlots(5);

        // When, Then: 룰렛을 만들면 예외가 난다
        Assert.Throws<ArgumentException>(() => new Roulette(slots));
    }

    [Test]
    public void 생성자_칸이_7개이면_예외가_난다()
    {
        // Given: 칸이 7개인 표
        List<RouletteSlot> slots = CreateSlots(7);

        // When, Then: 룰렛을 만들면 예외가 난다
        Assert.Throws<ArgumentException>(() => new Roulette(slots));
    }

    [Test]
    public void 생성자_수량이_0인_칸이_있으면_예외가_난다()
    {
        // Given: 3번 칸의 수량이 0인 표
        List<RouletteSlot> slots = CreateSlots(Roulette.SlotCount);
        slots[2] = CreateSlot(CurrencyType.Gem, 0, 1);

        // When, Then: 룰렛을 만들면 예외가 난다
        Assert.Throws<ArgumentException>(() => new Roulette(slots));
    }

    [Test]
    public void 생성자_가중치가_음수인_칸이_있으면_예외가_난다()
    {
        // Given: 3번 칸의 가중치가 -1인 표
        List<RouletteSlot> slots = CreateSlots(Roulette.SlotCount);
        slots[2] = CreateSlot(CurrencyType.Gem, 3, -1);

        // When, Then: 룰렛을 만들면 예외가 난다
        Assert.Throws<ArgumentException>(() => new Roulette(slots));
    }

    [Test]
    public void 생성자_가중치가_전부_0이면_예외가_난다()
    {
        // Given: 가중치가 전부 0인 표
        List<RouletteSlot> slots = CreateSlots(Roulette.SlotCount, 0, 0, 0, 0, 0, 0);

        // When, Then: 룰렛을 만들면 예외가 난다
        Assert.Throws<ArgumentException>(() => new Roulette(slots));
    }

    // 테스트에 쓰는 날짜 (2026-12-09, 12-10)
    private static readonly DateTime Day9 = new DateTime(2026, 12, 9);
    private static readonly DateTime Day10 = new DateTime(2026, 12, 10);

    // 기본 보상 표와 저장된 상태(사용 횟수, 센 날짜, 날짜 손상 여부)로 룰렛을 만든다.
    private static Roulette CreateStoredRoulette(int usedCount, DateTime? usedDate, bool isUsedDateCorrupted, DateTime today)
    {
        // 1단계: 기본 보상 표를 만든다.
        List<RouletteSlot> slots = CreateSlots(Roulette.SlotCount);

        // 2단계: 저장된 상태로 룰렛을 만들어 돌려준다.
        return new Roulette(slots, usedCount, usedDate, isUsedDateCorrupted, today);
    }

    // 새로 만든 룰렛을 date에 count번 돌린다.
    private static Roulette CreateSpunRoulette(DateTime date, int count)
    {
        // 1단계: 처음 상태의 룰렛을 만든다.
        Roulette roulette = CreateRoulette();

        // 2단계: date에 count번 돌린다.
        for (int i = 0; i < count; i++)
        {
            roulette.TrySpin(date, 0, out RouletteSpinResult _);
        }

        return roulette;
    }

    [Test]
    public void GetRemainingCount_저장_기록이_없으면_3이고_CanSpin은_true다()
    {
        // Given: 저장 기록이 없는 룰렛
        Roulette roulette = CreateRoulette();

        // When: 2026-12-09의 남은 횟수와 돌릴 수 있는지를 물으면
        int remaining = roulette.GetRemainingCount(Day9);
        bool canSpin = roulette.CanSpin(Day9);

        // Then: 3이고 돌릴 수 있다
        Assert.AreEqual(3, remaining);
        Assert.IsTrue(canSpin);
    }

    [Test]
    public void TrySpin_한_번_돌리면_남은_횟수_2_사용_횟수_1_센_날짜_오늘이다()
    {
        // Given: 저장 기록이 없는 룰렛
        Roulette roulette = CreateRoulette();

        // When: 2026-12-09에 한 번 돌리면
        bool isSpun = roulette.TrySpin(Day9, 0, out RouletteSpinResult _);

        // Then: 성공하고 남은 횟수는 2, 사용 횟수는 1, 센 날짜는 2026-12-09다
        Assert.IsTrue(isSpun);
        Assert.AreEqual(2, roulette.GetRemainingCount(Day9));
        Assert.AreEqual(1, roulette.UsedCount);
        Assert.AreEqual(Day9, roulette.UsedDate);
    }

    [Test]
    public void GetRemainingCount_같은_날_3번_돌리면_0이고_CanSpin은_false다()
    {
        // Given: 같은 날 3번 돌린 룰렛
        Roulette roulette = CreateSpunRoulette(Day9, 3);

        // When: 남은 횟수와 돌릴 수 있는지를 물으면
        int remaining = roulette.GetRemainingCount(Day9);
        bool canSpin = roulette.CanSpin(Day9);

        // Then: 0이고 돌릴 수 없다
        Assert.AreEqual(0, remaining);
        Assert.IsFalse(canSpin);
    }

    [Test]
    public void TrySpin_같은_날_4번째는_실패하고_상태가_그대로다()
    {
        // Given: 같은 날 3번 돌린 룰렛
        Roulette roulette = CreateSpunRoulette(Day9, 3);

        // When: 4번째로 돌리면
        bool isSpun = roulette.TrySpin(Day9, 0, out RouletteSpinResult result);

        // Then: 실패하고 결과는 default이며 사용 횟수와 센 날짜는 그대로다
        Assert.IsFalse(isSpun);
        Assert.AreEqual(default(RouletteSpinResult), result);
        Assert.AreEqual(3, roulette.UsedCount);
        Assert.AreEqual(Day9, roulette.UsedDate);
    }

    [Test]
    public void GetRemainingCount_다음_날이면_3이다()
    {
        // Given: 2026-12-09에 3번 돌린 룰렛
        Roulette roulette = CreateSpunRoulette(Day9, 3);

        // When: 2026-12-10의 남은 횟수를 물으면
        int remaining = roulette.GetRemainingCount(Day10);

        // Then: 3이다
        Assert.AreEqual(3, remaining);
    }

    [Test]
    public void TrySpin_다음_날_돌리면_성공하고_사용_횟수_1_센_날짜_다음_날이다()
    {
        // Given: 2026-12-09에 3번 돌린 룰렛
        Roulette roulette = CreateSpunRoulette(Day9, 3);

        // When: 2026-12-10에 돌리면
        bool isSpun = roulette.TrySpin(Day10, 0, out RouletteSpinResult _);

        // Then: 성공하고 사용 횟수는 1, 센 날짜는 2026-12-10이다
        Assert.IsTrue(isSpun);
        Assert.AreEqual(1, roulette.UsedCount);
        Assert.AreEqual(Day10, roulette.UsedDate);
    }

    [Test]
    public void GetRemainingCount_시계를_과거로_돌리면_횟수가_되돌아오지_않는다()
    {
        // Given: 사용 횟수 3, 센 날짜 2026-12-10으로 불러온 룰렛
        Roulette roulette = CreateStoredRoulette(3, Day10, false, Day9);

        // When: 2026-12-09의 남은 횟수를 물으면
        int remaining = roulette.GetRemainingCount(Day9);

        // Then: 0이다
        Assert.AreEqual(0, remaining);
    }

    [Test]
    public void TrySpin_시계가_과거여도_횟수가_남았으면_돌려지고_센_날짜는_그대로다()
    {
        // Given: 사용 횟수 2, 센 날짜 2026-12-10으로 불러온 룰렛
        Roulette roulette = CreateStoredRoulette(2, Day10, false, Day9);

        // When: 2026-12-09에 돌리면
        bool isSpun = roulette.TrySpin(Day9, 0, out RouletteSpinResult _);

        // Then: 성공하고 사용 횟수는 3이며 센 날짜는 2026-12-10 그대로다
        Assert.IsTrue(isSpun);
        Assert.AreEqual(3, roulette.UsedCount);
        Assert.AreEqual(Day10, roulette.UsedDate);
    }

    [TestCase(-1)]
    [TestCase(4)]
    public void 생성자_사용_횟수가_범위_밖이면_그날은_0이고_다음_날은_3이다(int usedCount)
    {
        // Given: 사용 횟수가 범위 밖인 저장 값으로 불러온 룰렛
        Roulette roulette = CreateStoredRoulette(usedCount, Day9, false, Day9);

        // When: 2026-12-09와 2026-12-10의 남은 횟수를 물으면
        int sameDay = roulette.GetRemainingCount(Day9);
        int nextDay = roulette.GetRemainingCount(Day10);

        // Then: 그날은 0, 다음 날은 3이다
        Assert.AreEqual(0, sameDay);
        Assert.AreEqual(3, nextDay);
    }

    [Test]
    public void 생성자_센_날짜가_손상됐으면_그날은_0이고_다음_날은_3이다()
    {
        // Given: 센 날짜를 읽지 못했다는 표시로 불러온 룰렛
        Roulette roulette = CreateStoredRoulette(1, null, true, Day9);

        // When: 2026-12-09와 2026-12-10의 남은 횟수를 물으면
        int sameDay = roulette.GetRemainingCount(Day9);
        int nextDay = roulette.GetRemainingCount(Day10);

        // Then: 그날은 0, 다음 날은 3이다
        Assert.AreEqual(0, sameDay);
        Assert.AreEqual(3, nextDay);
    }

    [Test]
    public void TrySpin_가중치_1대3과_roll_0_25이면_1번_칸이_뽑히고_횟수가_1_늘어난다()
    {
        // Given: 가중치가 1 / 3 / 0 / 0 / 0 / 0인 룰렛
        Roulette roulette = CreateRoulette(1, 3, 0, 0, 0, 0);

        // When: roll 0.25로 돌리면
        bool isSpun = roulette.TrySpin(Day9, 0.25, out RouletteSpinResult result);

        // Then: 성공하고 1번 칸이 뽑히며 사용 횟수는 1이다
        Assert.IsTrue(isSpun);
        Assert.AreEqual(1, result.SlotIndex);
        Assert.AreEqual(1, roulette.UsedCount);
    }
}
