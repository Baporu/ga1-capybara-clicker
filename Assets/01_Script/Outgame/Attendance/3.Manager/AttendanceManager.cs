using System;
using System.Collections.Generic;
using UnityEngine;

// 출석 보상 표로 Attendance를 만들고 조회를 맡는 싱글톤 클래스. UI를 모른다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 출석 상태 엔티티
    private Attendance _attendance;

    // 오늘 날짜를 알려 주는 시간 공급자
    private ITimeProvider _timeProvider;

    // 수령에 성공하면 바뀐 출석 상태를 담아 낸다
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;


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

        // 오늘 날짜는 시스템 시계에서 얻는다.
        _timeProvider = new SystemTimeProvider();
    }

    // 출석 상태를 읽기 전용으로 돌려준다
    public IReadOnlyAttendance Get()
    {
        // 출석 상태를 읽기 전용으로 돌려준다.
        return _attendance;
    }

    // 오늘 수령할 수 있는지 돌려준다
    public bool CanClaim()
    {
        // 오늘 날짜를 엔티티에 넘겨 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.CanClaim(today);
    }

    // 오늘 보상을 수령한다. 실패하면 reward는 default이고 이벤트를 내지 않는다
    public bool TryClaim(out Currency reward)
    {
        // 1단계: 오늘 날짜로 엔티티에 수령을 맡긴다.
        DateTime today = _timeProvider.Today;
        if (!_attendance.TryClaim(today, out reward))
        {
            return false;
        }

        // 2단계: 바뀐 상태를 이벤트로 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
        return true;
    }

    // day일차가 받은 칸인지 돌려준다
    public bool IsDayClaimed(int day)
    {
        // 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.IsDayClaimed(day, today);
    }

    // 강조할 칸의 일차를 돌려준다
    public int? GetHighlightedDay()
    {
        // 오늘 날짜를 채워 엔티티에 묻는다.
        DateTime today = _timeProvider.Today;
        return _attendance.GetHighlightedDay(today);
    }
}
