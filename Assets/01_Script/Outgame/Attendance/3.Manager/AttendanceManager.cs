using System;
using System.Collections.Generic;
using UnityEngine;

// 출석 보상 표로 Attendance를 만들고 조회를 맡는 싱글톤 클래스. UI를 모른다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 출석 상태 엔티티
    private Attendance _attendance;


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 보상 표가 연결됐는지 확인한다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("AttendanceManager에 AttendanceRewardTableSO가 연결되지 않았습니다.");
        }

        // 보상 표의 줄로 출석 엔티티를 만든다. 표가 잘못됐으면 여기서 예외가 난다.
        IReadOnlyList<AttendanceReward> rewards = _rewardTable.Rewards;
        _attendance = new Attendance(rewards);
    }

    // 출석 상태를 읽기 전용으로 돌려준다
    public IReadOnlyAttendance Get()
    {
        // 출석 상태를 읽기 전용으로 돌려준다.
        return _attendance;
    }
}
