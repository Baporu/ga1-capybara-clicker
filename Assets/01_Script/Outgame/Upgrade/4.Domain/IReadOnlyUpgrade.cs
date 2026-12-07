// 업그레이드를 읽기만 하는 약속. 레벨을 바꾸는 TryLevelUp은 없다.
public interface IReadOnlyUpgrade
{
    // 업그레이드 종류
    UpgradeType Type { get; }

    // 기획 값
    UpgradeSpec Spec { get; }

    // 지금 레벨
    int Level { get; }

    // 최대 레벨인지 여부
    bool IsMaxLevel { get; }

    // 다음 레벨로 올리는 데 드는 비용
    Currency Cost { get; }

    // 지금 레벨의 효과
    double Effect { get; }
}
