using System;
using System.Collections.Generic;

// cherry-augments.json의 증강 하나를 담는 데이터 클래스 (JsonUtility 직렬화용이라 public 필드를 쓴다)
[Serializable]
public class AugmentData
{
    public int id;
    public string augmentNameId;
    public string nameTRA;
    public string simpleNameTRA;
    public string summaryDescription;
    public string augmentSmallIconPath;
    public string augmentLargeIconPath;
    public string rarity;
    public List<string> augmentDisplayTags;
}


// 루트가 배열인 JSON을 JsonUtility로 읽기 위한 감싸기 클래스
[Serializable]
public class AugmentListWrapper
{
    public List<AugmentData> items;
}
