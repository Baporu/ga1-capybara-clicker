using System;
using System.Globalization;
using UnityEngine;

// 룰렛 상태를 PlayerPrefs에 계정별로 저장하는 저장소. 사용 횟수는 정수, 센 날짜는 yyyy-MM-dd 문자열로 둔다.
public class PlayerPrefsRouletteRepository : IRouletteRepository
{
    private const string UsedCountKeySuffix = "_Roulette_UsedCount";
    private const string UsedDateKeySuffix = "_Roulette_UsedDate";
    private const string DateFormat = "yyyy-MM-dd";

    // 저장 키 앞에 붙일 로그인한 계정의 이메일
    private readonly string _email;


    public PlayerPrefsRouletteRepository(string email)
    {
        // 계정마다 따로 저장하도록 이메일을 들고 있는다
        _email = email;
    }

    public int LoadUsedCount()
    {
        // 1단계: 사용 횟수의 저장 키를 만든다
        string key = GetUsedCountKey();

        // 2단계: 저장된 사용 횟수를 그대로 꺼낸다 (없으면 0, 범위 판단은 엔티티가 한다)
        return PlayerPrefs.GetInt(key, 0);
    }

    public bool TryLoadUsedDate(out DateTime? usedDate)
    {
        // 1단계: 센 날짜의 저장 키를 만든다
        string key = GetUsedDateKey();

        // 2단계: 저장된 값이 없으면 기록 없음이다
        if (!PlayerPrefs.HasKey(key))
        {
            usedDate = null;
            return true;
        }

        // 3단계: 저장된 문자열을 yyyy-MM-dd 날짜로 읽는다
        string dateText = PlayerPrefs.GetString(key);
        bool isParsed = DateTime.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date);

        // 4단계: 읽지 못하면 손상이다
        if (!isParsed)
        {
            usedDate = null;
            return false;
        }

        usedDate = date;
        return true;
    }

    public void Save(int usedCount, DateTime usedDate)
    {
        // 1단계: 두 값의 저장 키를 만든다
        string usedCountKey = GetUsedCountKey();
        string usedDateKey = GetUsedDateKey();

        // 2단계: 센 날짜를 yyyy-MM-dd 문자열로 바꾼다
        string dateText = usedDate.ToString(DateFormat, CultureInfo.InvariantCulture);

        // 3단계: 두 값을 함께 저장한다
        PlayerPrefs.SetInt(usedCountKey, usedCount);
        PlayerPrefs.SetString(usedDateKey, dateText);
    }

    // 사용 횟수의 저장 키를 만드는 유일한 곳 (예: {이메일}_Roulette_UsedCount)
    private string GetUsedCountKey()
    {
        return _email + UsedCountKeySuffix;
    }

    // 센 날짜의 저장 키를 만드는 유일한 곳 (예: {이메일}_Roulette_UsedDate)
    private string GetUsedDateKey()
    {
        return _email + UsedDateKeySuffix;
    }
}
