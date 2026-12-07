// 업그레이드 레벨을 불러오고 저장하는 저장소의 약속. 저장 방법은 구현 클래스가 정한다.
public interface IUpgradeRepository
{
    // 업그레이드 종류의 레벨을 돌려준다
    int LoadLevel(UpgradeType type);

    // 업그레이드 종류의 레벨을 저장한다
    void SaveLevel(UpgradeType type, int level);
}
