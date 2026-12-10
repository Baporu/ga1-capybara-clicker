using System;
using UnityEngine;

// 룰렛 회전 연출의 기획 값(등속 시간, 감속 시간, 최소 회전량). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class RouletteSpinSettings
{
    [SerializeField] private float _constantDuration = 1.5f;
    [SerializeField] private float _decelerationDuration = 2.5f;
    [SerializeField] private float _minTotalAngle = 1800f;

    // 일정한 속도로 도는 시간(초)
    public float ConstantDuration => _constantDuration;

    // 서서히 느려지며 멈추는 시간(초)
    public float DecelerationDuration => _decelerationDuration;

    // 최소 회전량(도). 1800이면 5바퀴다
    public float MinTotalAngle => _minTotalAngle;
}
