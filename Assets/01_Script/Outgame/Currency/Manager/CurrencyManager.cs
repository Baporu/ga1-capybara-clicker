using System;

// 종류별 재화 잔액을 배열 하나에 들고 더하기·쓰기를 맡는 싱글톤 클래스
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    // 종류별 보유 재화 (인덱스는 CurrencyType 값)
    private readonly double[] _balances = new double[(int)CurrencyType.Count];

    // 재화가 바뀔 때 바뀐 종류를 담아 호출되는 이벤트
    public event Action<CurrencyType> OnCurrencyChanged;

    // 잔액을 저장하고 불러오는 저장소
    private ICurrencyRepository _repository;


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 저장소를 만든다.
        _repository = new PlayerPrefsCurrencyRepository();

        // 저장된 잔액을 불러온다.
        LoadBalances();
    }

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

        // 바뀐 종류의 잔액만 저장한다.
        SaveBalance(type);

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

        // 바뀐 종류의 잔액만 저장한다.
        SaveBalance(type);

        // 바뀐 종류를 구독자에게 알린다.
        OnCurrencyChanged?.Invoke(type);
        return true;
    }

    // 재화 종류마다 저장소에서 잔액을 불러와 배열을 채운다.
    private void LoadBalances()
    {
        for (int i = 0; i < _balances.Length; i++)
        {
            // 배열 인덱스에 해당하는 재화 종류를 구한다.
            CurrencyType type = (CurrencyType)i;

            // 저장소에서 불러온 잔액을 배열에 넣는다.
            _balances[i] = _repository.Load(type);
        }
    }

    // 한 종류의 잔액을 저장소에 저장한다.
    private void SaveBalance(CurrencyType type)
    {
        // 해당 종류의 현재 잔액을 꺼낸다.
        double balance = _balances[(int)type];

        // 저장소에 저장한다.
        _repository.Save(type, balance);
    }
}
