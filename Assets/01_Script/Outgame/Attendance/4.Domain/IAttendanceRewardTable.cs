using System.Collections.Generic;

// 7칸의 출석 보상 목록을 내주는 공통 인터페이스. ScriptableObject 표와 서버 DTO 표가 함께 구현한다.
public interface IAttendanceRewardTable
{
    // 출석 보상 목록 (리스트 순서가 일차 순서)
    IReadOnlyList<IAttendanceReward> Rewards { get; }
}
