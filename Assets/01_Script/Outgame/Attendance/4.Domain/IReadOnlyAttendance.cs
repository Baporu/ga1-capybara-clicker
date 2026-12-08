// 출석 상태를 읽기만 하는 약속. 상태를 바꾸는 메서드는 없다.
public interface IReadOnlyAttendance
{
    // 지금 바퀴에서 받은 칸 수 (0~7)
    int ClaimedCount { get; }

    // day일차(1~7)의 보상
    Currency GetReward(int day);
}
