using System;
using System.Collections.Generic;

// 에디터 툴이 만든 증강 설명 JSON의 항목 하나 (JsonUtility 직렬화용이라 public 필드를 쓴다)
[Serializable]
public class AugmentTooltipEntry
{
    public int id;
    public string augmentNameId;
    public string nameKo;
    public string rarity;
    public string augmentSmallIconPath;
    public string augmentLargeIconPath;
    public string key;
    public string text;
    public string summaryKey;
    public string summary;
}


// 에디터 툴이 만든 증강 설명 JSON 파일 전체
[Serializable]
public class AugmentTooltipFile
{
    public string patch;
    public List<AugmentTooltipEntry> entries;
}
