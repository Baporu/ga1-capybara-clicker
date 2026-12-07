using System;

// 종류별 재화 잔액을 배열 하나에 들고 더하기·쓰기를 맡는 싱글톤 클래스
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    // 종류별 보유 재화 (인덱스는 CurrencyType 값)
    private readonly double[] _balances = new double[(int)CurrencyType.Count];

    // 재화가 바뀔 때 바뀐 종류를 담아 호출되는 이벤트
    public event Action<CurrencyType> OnCurrencyChanged;


    public double Get(CurrencyType type)
    {
        // 해당 종류의 잔액을 돌려준다.
        return _balances[(int)type];
    }

    public void Add(CurrencyType type, double amount)
    {
        // 0 이하면 아무것도 하지 않는다.
        if (amount <= 0)
        {
            return;
        }

        // 해당 종류의 잔액에 더한다.
        _balances[(int)type] += amount;

        // 바뀐 종류를 구독자에게 알린다.
        OnCurrencyChanged?.Invoke(type);
    }

    public bool TrySpend(CurrencyType type, double amount)
    {
        // 0 이하이거나 잔액이 모자라면 실패한다.
        if (amount <= 0 || _balances[(int)type] < amount)
        {
            return false;
        }

        // 해당 종류의 잔액에서 뺀다.
        _balances[(int)type] -= amount;

        // 바뀐 종류를 구독자에게 알린다.
        OnCurrencyChanged?.Invoke(type);
        return true;
    }
}
