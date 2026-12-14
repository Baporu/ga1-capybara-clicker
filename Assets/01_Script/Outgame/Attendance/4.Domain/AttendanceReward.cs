using System;
using UnityEngine;

// 출석 한 칸의 보상 기획 값(재화 종류와 수량). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class AttendanceReward : IAttendanceReward
{
    [SerializeField] private CurrencyType _type;
    [SerializeField] private double _amount;

    // 보상 재화 종류
    public CurrencyType Type => _type;

    // 보상 수량
    public double Amount => _amount;
}
