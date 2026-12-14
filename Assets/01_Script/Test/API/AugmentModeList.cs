using System;
using System.Collections.Generic;

// augment-lists.json의 모드 하나(CHERRY, KIWI, KIWI_JADE)와 그 모드에 들어가는 증강 경로 목록 (JsonUtility 직렬화용이라 public 필드를 쓴다)
[Serializable]
public class AugmentModeList
{
    public string modeName;
    public List<string> augmentList;
}


// 루트가 배열인 JSON을 JsonUtility로 읽기 위한 감싸기 클래스
[Serializable]
public class AugmentModeListWrapper
{
    public List<AugmentModeList> items;
}
