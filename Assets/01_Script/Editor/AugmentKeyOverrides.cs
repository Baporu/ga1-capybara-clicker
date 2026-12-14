using System.Collections.Generic;

// 규칙(접두사·접미사·줄기)으로 못 찾는 증강을 augmentNameId → 스트링 테이블 키로 직접 지정하는 예외 표
public static class AugmentKeyOverrides
{
    public static readonly IReadOnlyDictionary<string, string> Table = new Dictionary<string, string>
    {
        // 다중 공격: _tooltip·_summary 없이 _quest_desc 계열만 있다.
        { "ARAM_Multishot", "multishot_quest_desc" },

        // 펜타킬 4종: 증강별 키가 없고 공용 설명 하나를 같이 쓴다.
        { "GoH_PentakillAug_Q", "kiwi_goh_pentakillaug_generic_tooltip" },
        { "GoH_PentakillAug_W", "kiwi_goh_pentakillaug_generic_tooltip" },
        { "GoH_PentakillAug_E", "kiwi_goh_pentakillaug_generic_tooltip" },
        { "GoH_PentakillAug_R", "kiwi_goh_pentakillaug_generic_tooltip" }
    };
}
