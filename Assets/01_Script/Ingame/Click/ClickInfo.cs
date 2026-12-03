using UnityEngine;

// 한 번의 클릭에 대한 대미지, 위치, 종류를 담는 구조체
public struct ClickInfo
{
    public double Damage { get; }
    public Vector2 HitPosition { get; }
    public ClickType ClickType { get; }

    public ClickInfo(double damage, Vector2 hitPosition, ClickType clickType)
    {
        Damage = damage;
        HitPosition = hitPosition;
        ClickType = clickType;
    }
}