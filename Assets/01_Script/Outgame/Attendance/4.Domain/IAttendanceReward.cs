// 출석 한 칸의 보상 기획 값을 읽는 공통 인터페이스. ScriptableObject 표와 서버 DTO 표가 함께 구현한다.
public interface IAttendanceReward
{
    // 보상 재화 종류
    CurrencyType Type { get; }

    // 보상 수량
    double Amount { get; }
}
