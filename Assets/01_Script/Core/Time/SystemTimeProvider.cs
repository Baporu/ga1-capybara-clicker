using System;

// 기기의 로컬 시계로 오늘 날짜를 알려 주는 클래스.
public class SystemTimeProvider : ITimeProvider
{
    // 오늘의 로컬 달력 날짜 (시각 부분은 0)
    public DateTime Today => DateTime.Now.Date;
}
