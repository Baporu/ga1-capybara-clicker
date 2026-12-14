using UnityEngine;

// 증강 등급. JSON에는 원본 문자열(kSilver 등)을 그대로 담고, 쓸 때 이 enum으로 바꾼다.
public enum AugmentRarity
{
    Unknown,
    Silver,
    Gold,
    Prismatic
}


// 등급 변환을 모아 둔 확장 메서드 (원본 문자열 → enum, enum → 한국어 이름)
public static class AugmentRarityExtensions
{
    public static string ToKoreanName(this AugmentRarity rarity)
    {
        // 화면에 보여줄 한국어 등급 이름을 돌려준다.
        switch (rarity)
        {
            case AugmentRarity.Silver:
                return "실버";
            case AugmentRarity.Gold:
                return "골드";
            case AugmentRarity.Prismatic:
                return "프리즘";
            default:
                return "알 수 없음";
        }
    }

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
