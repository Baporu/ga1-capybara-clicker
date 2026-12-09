using System.Collections.Generic;
using UnityEngine;

// 6칸의 RouletteSlot 목록을 들고 있는 ScriptableObject. 리스트 순서가 칸 번호(0번부터 시계 방향)다.
[CreateAssetMenu(fileName = "RouletteTable", menuName = "CapybaraClicker/Roulette Table")]
public class RouletteTableSO : ScriptableObject
{
    [SerializeField] private List<RouletteSlot> _slots = new List<RouletteSlot>();

    // 룰렛 칸 목록 (읽기 전용)
    public IReadOnlyList<RouletteSlot> Slots => _slots;
}
