using System;
using UnityEngine;

// 룰렛 한 칸의 기획 값(재화 종류, 수량, 가중치). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class RouletteSlot
{
    [SerializeField] private CurrencyType _type;
    [SerializeField] private double _amount;
    [SerializeField] private int _weight = 1;

    // 보상 재화 종류
    public CurrencyType Type => _type;

    // 보상 수량
    public double Amount => _amount;

    // 뽑힐 가중치. 0이면 뽑히지 않는다
    public int Weight => _weight;
}
