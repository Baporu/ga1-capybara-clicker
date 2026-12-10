using System;

// 오늘 날짜를 알려 주는 약속. 테스트에서 날짜를 바꿔 넣을 수 있게 시계를 감싼다.
public interface ITimeProvider
{
    // 오늘의 로컬 달력 날짜
    DateTime Today { get; }
}
