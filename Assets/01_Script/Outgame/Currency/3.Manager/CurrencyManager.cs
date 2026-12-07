using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 종류별 재화 잔액을 배열 하나에 들고 더하기·쓰기를 맡는 싱글톤 클래스
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private const string LoginSceneName = "LoginScene";


    // 종류별 보유 재화 (인덱스는 CurrencyType 값)
    private readonly Currency[] _balances = new Currency[(int)CurrencyType.Count];

    // 재화가 바뀔 때 바뀐 뒤의 잔액을 담아 호출되는 이벤트
    public event Action<Currency> OnCurrencyChanged;

    // 잔액을 저장하고 불러오는 저장소
    private ICurrencyRepository _repository;


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 로그인한 이메일이 없으면 경고를 남기고 LoginScene을 연다.
        AccountManager account = AccountManager.Instance;
        string email = account != null ? account.Email : null;
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogWarning("로그인한 이메일이 없어 LoginScene을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 이메일을 넘겨 저장소를 만든다.
        _repository = new PlayerPrefsCurrencyRepository(email);

        // 저장된 잔액을 불러온다.
        LoadBalances();
    }

    public Currency Get(CurrencyType type)
    {
        // 해당 종류의 잔액을 돌려준다.
        return _balances[(int)type];
    }

    public void Add(Currency amount)
    {
        // 0이면 아무것도 하지 않는다.
        if (amount.IsZero)
        {
            return;
        }

        // 해당 종류의 잔액에 더한다.
        int index = (int)amount.Type;
        _balances[index] = _balances[index] + amount;

        // 바뀐 종류의 잔액만 저장한다.
        Currency balance = _balances[index];
        _repository.Save(balance);

        // 바뀐 뒤의 잔액을 구독자에게 알린다.
        OnCurrencyChanged?.Invoke(balance);
    }

    public bool TrySpend(Currency amount)
    {
        // 0이거나 잔액이 모자라면 실패한다.
        int index = (int)amount.Type;
        if (amount.IsZero || _balances[index] < amount)
        {
            return false;
        }

        // 해당 종류의 잔액에서 뺀다.
        _balances[index] = _balances[index] - amount;

        // 바뀐 종류의 잔액만 저장한다.
        Currency balance = _balances[index];
        _repository.Save(balance);

        // 바뀐 뒤의 잔액을 구독자에게 알린다.
        OnCurrencyChanged?.Invoke(balance);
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
}
