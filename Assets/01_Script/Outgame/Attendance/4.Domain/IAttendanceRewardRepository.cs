using System;
using System.Collections;
using System.Collections.Generic;

// 출석 보상 표를 불러오는 약속. 어디서 어떻게 받아오는지는 구현체만 안다.
public interface IAttendanceRewardRepository
{
    // 보상 표를 불러와 onLoaded에 넘긴다. 불러오지 못하면 null을 넘긴다
    IEnumerator Load(Action<IReadOnlyList<AttendanceReward>> onLoaded);
}
