using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 업그레이드(Upgrade) 엔티티가 정해 둔 규칙대로 움직이는지 확인하는 테스트.
public class UpgradeTest
{
    private const double BaseCost = 100;
    private const double CostGrowth = 1.5;
    private const double EffectPerLevel = 2;
    private const int MaxLevel = 5;


    // 기획 값 필드가 비공개라서 JSON으로 채운 UpgradeSpec을 만든다.
    private static UpgradeSpec CreateSpec()
    {
        // 1단계: 소수점이 문화권에 흔들리지 않게 JSON 글자를 만든다.
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_type\":0,\"_costCurrency\":0,\"_baseCost\":{0},\"_costGrowth\":{1},\"_effectPerLevel\":{2},\"_maxLevel\":{3}}}",
            BaseCost,
            CostGrowth,
            EffectPerLevel,
            MaxLevel);

        // 2단계: JSON에서 기획 값을 만들어 돌려준다.
        return JsonUtility.FromJson<UpgradeSpec>(json);
    }

    [Test]
    public void 레벨_0이면_비용은_기본_비용이다()
    {
        // 준비: 레벨 0 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);

        // 실행: 비용을 읽는다.
        Currency cost = upgrade.Cost;

        // 확인: 기본 비용이어야 한다.
        Assert.That(cost.Amount, Is.EqualTo(BaseCost));
    }

    [Test]
    public void 레벨이_하나_오르면_비용에_비용_증가율이_곱해진다()
    {
        // 준비: 레벨 0 업그레이드의 비용을 기억한다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);
        double before = upgrade.Cost.Amount;

        // 실행: 레벨을 하나 올린다.
        upgrade.TryLevelUp();
        double after = upgrade.Cost.Amount;

        // 확인: 이전 비용에 비용 증가율을 곱한 값이어야 한다.
        Assert.That(after, Is.EqualTo(before * CostGrowth).Within(1e-9));
    }

    [Test]
    public void 레벨이_3이면_효과는_레벨당_효과_곱하기_3이다()
    {
        // 준비: 레벨 3 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 3);

        // 실행: 효과를 읽는다.
        double effect = upgrade.Effect;

        // 확인: 레벨당 효과 × 3이어야 한다.
        Assert.That(effect, Is.EqualTo(EffectPerLevel * 3));
    }

    [Test]
    public void 최대_레벨이면_레벨_올리기가_실패한다()
    {
        // 준비: 최대 레벨 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel);

        // 실행: 레벨을 올려 본다.
        bool result = upgrade.TryLevelUp();

        // 확인: 실패해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 최대_레벨이면_레벨이_오르지_않는다()
    {
        // 준비: 최대 레벨 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel);

        // 실행: 레벨을 올려 본다.
        upgrade.TryLevelUp();

        // 확인: 레벨이 그대로여야 한다.
        Assert.That(upgrade.Level, Is.EqualTo(MaxLevel));
    }

    [Test]
    public void 레벨이_0보다_작으면_만들_수_없다()
    {
        // 실행·확인: 레벨 -1로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(CreateSpec(), -1));
    }

    [Test]
    public void 레벨이_최대_레벨보다_크면_만들_수_없다()
    {
        // 실행·확인: 최대 레벨보다 1 큰 레벨로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(CreateSpec(), MaxLevel + 1));
    }
}
