using System;

// 스트링 테이블 키의 접두사. 선언 순서가 곧 탐색 우선순위다(kiwi가 cherry보다 먼저).
public enum AugmentKeyPrefix
{
    KiwiAramAugment,
    KiwiAugment,
    KiwiAram,
    Kiwi,
    CherryAugment,
    Cherry,
    Augment,
    None
}


// 스트링 테이블 키의 접미사. 선언 순서가 곧 탐색 우선순위다.
public enum AugmentKeySuffix
{
    Tooltip,
    Summary
}


// enum을 실제 키 문자열로 바꾸는 변환을 한 곳에 모은 클래스
public static class AugmentKeyEnumExtensions
{
    public static string ToKeyString(this AugmentKeyPrefix prefix)
    {
        // 접두사 enum을 키 앞부분 문자열로 바꾼다.
        switch (prefix)
        {
            case AugmentKeyPrefix.KiwiAramAugment:
                return "kiwi_aram_augment_";
            case AugmentKeyPrefix.KiwiAugment:
                return "kiwi_augment_";
            case AugmentKeyPrefix.KiwiAram:
                return "kiwi_aram_";
            case AugmentKeyPrefix.Kiwi:
                return "kiwi_";
            case AugmentKeyPrefix.CherryAugment:
                return "cherry_augment_";
            case AugmentKeyPrefix.Cherry:
                return "cherry_";
            case AugmentKeyPrefix.Augment:
                return "augment_";
            case AugmentKeyPrefix.None:
                return string.Empty;
            default:
                throw new ArgumentOutOfRangeException(nameof(prefix), prefix, null);
        }
    }

    public static string ToKeyString(this AugmentKeySuffix suffix)
    {
        // 접미사 enum을 키 뒷부분 문자열로 바꾼다.
        switch (suffix)
        {
            case AugmentKeySuffix.Tooltip:
                return "_tooltip";
            case AugmentKeySuffix.Summary:
                return "_summary";
            default:
                throw new ArgumentOutOfRangeException(nameof(suffix), suffix, null);
        }
    }
}
