using System;
using System.Globalization;
using UnityEngine;

// 출석 상태를 PlayerPrefs에 계정별로 저장하는 저장소. 받은 칸 수는 정수, 마지막 수령일은 yyyy-MM-dd 문자열로 둔다.
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    private const string ClaimedCountKeySuffix = "_Attendance_ClaimedCount";
    private const string LastClaimDateKeySuffix = "_Attendance_LastClaimDate";
    private const string DateFormat = "yyyy-MM-dd";

    // 저장 키 앞에 붙일 로그인한 계정의 이메일
    private readonly string _email;


    public PlayerPrefsAttendanceRepository(string email)
    {
        // 계정마다 따로 저장하도록 이메일을 들고 있는다
        _email = email;
    }

    public int LoadClaimedCount()
    {
        // 1단계: 받은 칸 수의 저장 키를 만든다
        string key = GetClaimedCountKey();

        // 2단계: 저장된 받은 칸 수를 꺼낸다 (없으면 0)
        int claimedCount = PlayerPrefs.GetInt(key, 0);

        // 3단계: 0부터 한 바퀴의 칸 수 사이로 맞춰 돌려준다
        return Mathf.Clamp(claimedCount, 0, Attendance.DayCount);
    }

    public bool TryLoadLastClaimDate(out DateTime? lastClaimDate)
    {
        // 1단계: 마지막 수령일의 저장 키를 만든다
        string key = GetLastClaimDateKey();

        // 2단계: 저장된 값이 없으면 기록 없음(첫 접속)이다
        if (!PlayerPrefs.HasKey(key))
        {
            lastClaimDate = null;
            return true;
        }

        // 3단계: 저장된 문자열을 yyyy-MM-dd 날짜로 읽는다
        string dateText = PlayerPrefs.GetString(key);
        bool isParsed = DateTime.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date);

        // 4단계: 읽지 못하면 손상이다
        if (!isParsed)
        {
            lastClaimDate = null;
            return false;
        }

        lastClaimDate = date;
        return true;
    }

    public void Save(int claimedCount, DateTime lastClaimDate)
    {
        // 1단계: 두 값의 저장 키를 만든다
        string claimedCountKey = GetClaimedCountKey();
        string lastClaimDateKey = GetLastClaimDateKey();

        // 2단계: 마지막 수령일을 yyyy-MM-dd 문자열로 바꾼다
        string dateText = lastClaimDate.ToString(DateFormat, CultureInfo.InvariantCulture);

        // 3단계: 두 값을 함께 저장한다
        PlayerPrefs.SetInt(claimedCountKey, claimedCount);
        PlayerPrefs.SetString(lastClaimDateKey, dateText);
    }

    // 받은 칸 수의 저장 키를 만드는 유일한 곳 (예: {이메일}_Attendance_ClaimedCount)
    private string GetClaimedCountKey()
    {
        return _email + ClaimedCountKeySuffix;
    }

    // 마지막 수령일의 저장 키를 만드는 유일한 곳 (예: {이메일}_Attendance_LastClaimDate)
    private string GetLastClaimDateKey()
    {
        return _email + LastClaimDateKeySuffix;
    }
}
