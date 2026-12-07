using System.Globalization;
using UnityEngine;

// 재화 잔액을 PlayerPrefs에 문자열로 저장하는 저장소
public class PlayerPrefsCurrencyRepository : ICurrencyRepository
{
    private const string KeyPrefix = "Currency_";


    public double Load(CurrencyType type)
    {
        // 재화 종류의 저장 키를 만든다
        string key = GetKey(type);

        // 저장된 문자열을 꺼낸다 (없으면 빈 문자열)
        string saved = PlayerPrefs.GetString(key, string.Empty);

        // 숫자로 읽히면 그 값을, 아니면 0을 돌려준다
        if (double.TryParse(saved, NumberStyles.Float, CultureInfo.InvariantCulture, out double balance))
        {
            return balance;
        }

        return 0;
    }

    public void Save(CurrencyType type, double balance)
    {
        // 재화 종류의 저장 키를 만든다
        string key = GetKey(type);

        // 문화권과 상관없이 같은 형식의 문자열로 바꾼다
        string value = balance.ToString("R", CultureInfo.InvariantCulture);

        // 문자열을 저장한다
        PlayerPrefs.SetString(key, value);
    }

    // 재화 종류별 저장 키를 만드는 유일한 곳
    private static string GetKey(CurrencyType type)
    {
        return KeyPrefix + type;
    }
}
