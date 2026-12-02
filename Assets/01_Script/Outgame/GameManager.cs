using System;
using UnityEngine;

// 클릭 파워와 자동 클릭 파워, 재화와 같은 게임의 전역 데이터를 관리하는 싱글톤 클래스
public class GameManager : SingletonBehaviour<GameManager>
{
    // 클릭 한 번당 대미지(골드)
    [SerializeField] private double _clickPower = 1f;
    // 오리 자동 공격 한 번당 대미지(골드)
    [SerializeField] private double _autoPower = 1f;

    // 현재 보유 중인 재화들
    private double _gold;
    private double _gem;

    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;

    public double Gold => _gold;
    public double Gem => _gem;

    // 재화(골드·젬)가 바뀔 때 호출되는 이벤트
    public event Action OnCurrencyChanged;


    public void AddGold(double amount)
    {
        // 0 이하면 아무것도 하지 않는다.
        if (amount <= 0)
        {
            return;
        }

        // 골드를 더한다.
        _gold += amount;

        // 재화가 바뀌었음을 구독자에게 알린다.
        OnCurrencyChanged?.Invoke();
    }
}