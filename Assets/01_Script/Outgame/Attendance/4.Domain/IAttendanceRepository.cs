using System;

// 출석 상태(받은 칸 수, 마지막 수령일)를 불러오고 저장하는 저장소의 약속. 저장 방법은 구현 클래스가 정한다.
public interface IAttendanceRepository
{
    // 저장된 받은 칸 수. 구현체가 0~7로 맞춰 돌려준다
    int LoadClaimedCount();

    // 저장된 마지막 수령일. 기록이 없으면 true와 null, 날짜로 읽지 못하면(손상) false와 null
    bool TryLoadLastClaimDate(out DateTime? lastClaimDate);

    // 받은 칸 수와 마지막 수령일을 함께 저장한다
    void Save(int claimedCount, DateTime lastClaimDate);
}
