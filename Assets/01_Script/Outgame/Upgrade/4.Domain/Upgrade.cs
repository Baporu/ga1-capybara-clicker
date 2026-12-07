using System;

// 업그레이드 기획 값(UpgradeSpec) 하나와 지금 레벨을 들고 있는 엔티티. 종류(Type)로 서로를 구별한다.
public class Upgrade : IReadOnlyUpgrade
{
    private readonly UpgradeSpec _spec;
    private int _level;

    // 업그레이드 종류 (엔티티를 구별하는 값)
    public UpgradeType Type => _spec.Type;

    // 기획 값
    public UpgradeSpec Spec => _spec;

    // 지금 레벨
    public int Level => _level;

    // 최대 레벨인지 여부
    public bool IsMaxLevel => _level >= _spec.MaxLevel;

    // 지금 레벨에서 다음 레벨로 올리는 데 드는 비용 (기본 비용 × 비용 증가율^레벨)
    public Currency Cost
    {
        get
        {
            // 1단계: 비용 증가율을 레벨만큼 거듭제곱한다
            double growth = Math.Pow(_spec.CostGrowth, _level);

            // 2단계: 기본 비용에 곱해 비용 재화로 돌려준다
            double amount = _spec.BaseCost * growth;
            return new Currency(_spec.CostCurrency, amount);
        }
    }

    // 지금 레벨의 효과 (레벨당 효과 × 레벨)
    public double Effect => _spec.EffectPerLevel * _level;


    public Upgrade(UpgradeSpec spec, int level = 0)
    {
        // 1단계: 기획 값이 말이 되는지 확인한다
        ValidateSpec(spec);

        // 2단계: 레벨이 0부터 최대 레벨 사이인지 확인한다
        if (level < 0 || level > spec.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), $"{spec.Type}: 레벨은 0부터 최대 레벨({spec.MaxLevel})까지여야 합니다. 현재 값: {level}");
        }

        // 3단계: 검증을 통과한 값만 저장한다
        _spec = spec;
        _level = level;
    }

    // 레벨을 하나 올린다. 최대 레벨이면 올리지 않고 false를 돌려준다
    public bool TryLevelUp()
    {
        // 1단계: 최대 레벨이면 실패한다
        if (IsMaxLevel)
        {
            return false;
        }

        // 2단계: 레벨을 하나 올린다
        _level++;
        return true;
    }

    // 기획 값이 말이 되는지 확인하고, 아니면 어떤 값이 잘못됐는지 적은 예외를 던진다
    private static void ValidateSpec(UpgradeSpec spec)
    {
        // 1단계: 기획 값 자체가 있는지 확인한다
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec), "UpgradeSpec이 null입니다.");
        }

        // 2단계: 기본 비용은 0보다 커야 한다 (NaN·무한대도 막는다)
        if (!(spec.BaseCost > 0) || double.IsInfinity(spec.BaseCost))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), $"{spec.Type}: 기본 비용은 0보다 큰 유한한 수여야 합니다. 현재 값: {spec.BaseCost}");
        }

        // 3단계: 비용 증가율은 1보다 커야 한다
        if (!(spec.CostGrowth > 1) || double.IsInfinity(spec.CostGrowth))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), $"{spec.Type}: 비용 증가율은 1보다 큰 유한한 수여야 합니다. 현재 값: {spec.CostGrowth}");
        }

        // 4단계: 레벨당 효과는 0보다 커야 한다
        if (!(spec.EffectPerLevel > 0) || double.IsInfinity(spec.EffectPerLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), $"{spec.Type}: 레벨당 효과는 0보다 큰 유한한 수여야 합니다. 현재 값: {spec.EffectPerLevel}");
        }

        // 5단계: 최대 레벨은 0보다 커야 한다
        if (spec.MaxLevel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), $"{spec.Type}: 최대 레벨은 0보다 커야 합니다. 현재 값: {spec.MaxLevel}");
        }
    }
}
