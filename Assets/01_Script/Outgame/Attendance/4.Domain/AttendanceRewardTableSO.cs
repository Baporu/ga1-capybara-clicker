using System.Collections.Generic;
using UnityEngine;

// 7칸의 AttendanceReward 목록을 들고 있는 ScriptableObject. 리스트 순서가 일차 순서다.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "CapybaraClicker/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject, IAttendanceRewardTable
{
    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    // 출석 보상 목록 (읽기 전용)
    public IReadOnlyList<IAttendanceReward> Rewards => _rewards;
}
