using UnityEngine;

// 증강 등급. JSON에는 원본 문자열(kSilver 등)을 그대로 담고, 쓸 때 이 enum으로 바꾼다.
public enum AugmentRarity
{
    Unknown,
    Silver,
    Gold,
    Prismatic
}


// 원본 등급 문자열을 AugmentRarity로 바꾸는 확장 메서드
public static class AugmentRarityExtensions
{
    public static AugmentRarity ToAugmentRarity(this string raw)
    {
        // 원본 문자열에 맞는 등급을 돌려주고, 모르는 값은 경고 후 Unknown으로 둔다.
        switch (raw)
        {
            case "kSilver":
                return AugmentRarity.Silver;
            case "kGold":
                return AugmentRarity.Gold;
            case "kPrismatic":
                return AugmentRarity.Prismatic;
            default:
                Debug.LogWarning($"알 수 없는 증강 등급입니다: {raw}");
                return AugmentRarity.Unknown;
        }
    }
}
