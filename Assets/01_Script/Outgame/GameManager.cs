using UnityEngine;

// 게임 전반의 공용 수치를 보관하는 매니저
public class GameManager : SingletonBehaviour<GameManager>
{
    // 클릭 한 번당 대미지(골드)
    [SerializeField] private double _clickPower = 1f;
    // 오리 자동 공격 한 번당 대미지(골드)
    [SerializeField] private double _autoPower = 1f;

    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;

    // 현재 보유 중인 골드
    private double _gold;
    public double Gold => _gold;

    public void AddGold(double amount)
    {
        // 0 이하면 아무것도 하지 않는다.
        if (amount <= 0)
        {
            return;
        }

        // 골드를 더한다.
        _gold += amount;

        // 현재 골드를 Console에 출력한다.
        Debug.Log($"골드: {_gold}");
    }
}