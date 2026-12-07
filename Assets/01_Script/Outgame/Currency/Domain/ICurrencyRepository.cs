// 재화 잔액을 불러오고 저장하는 저장소의 약속. 저장 방법은 구현 클래스가 정한다.
public interface ICurrencyRepository
{
    // 재화 종류의 잔액을 돌려준다
    Currency Load(CurrencyType type);

    // 재화 하나(종류와 잔액)를 저장한다
    void Save(Currency balance);
}
