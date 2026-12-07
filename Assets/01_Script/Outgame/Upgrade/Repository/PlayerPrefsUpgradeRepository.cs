using UnityEngine;

// 업그레이드 레벨을 PlayerPrefs에 정수로 저장하는 저장소
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "UpgradeLevel_";


    public int LoadLevel(UpgradeType type)
    {
        // 업그레이드 종류의 저장 키를 만든다
        string key = GetKey(type);

        // 저장된 레벨을 꺼낸다 (없으면 0)
        int level = PlayerPrefs.GetInt(key, 0);

        // 음수는 0으로 바로잡아 돌려준다
        return Mathf.Max(level, 0);
    }

    public void SaveLevel(UpgradeType type, int level)
    {
        // 업그레이드 종류의 저장 키를 만든다
        string key = GetKey(type);

        // 레벨을 저장한다
        PlayerPrefs.SetInt(key, level);
    }

    // 업그레이드 종류별 저장 키를 만드는 유일한 곳
    private static string GetKey(UpgradeType type)
    {
        return KeyPrefix + type;
    }
}
