using System;

// 룰렛 상태(사용 횟수, 센 날짜)를 불러오고 저장하는 저장소의 약속. 저장 방법은 구현 클래스가 정한다.
public interface IRouletteRepository
{
    // 저장된 사용 횟수. 보정 없이 읽은 값 그대로 돌려준다 (기록이 없으면 0)
    int LoadUsedCount();

    // 저장된 센 날짜. 기록이 없으면 true와 null, 날짜로 읽지 못하면(손상) false와 null
    bool TryLoadUsedDate(out DateTime? usedDate);

    // 사용 횟수와 센 날짜를 함께 저장한다
    void Save(int usedCount, DateTime usedDate);
}
