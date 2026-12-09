using System.Collections.Generic;
using UnityEngine;

// 6칸의 RouletteSlot 목록과 회전 연출 설정을 들고 있는 ScriptableObject. 리스트 순서가 칸 번호다.
[CreateAssetMenu(fileName = "RouletteTable", menuName = "CapybaraClicker/Roulette Table")]
public class RouletteTableSO : ScriptableObject
{
    [SerializeField] private List<RouletteSlot> _slots = new List<RouletteSlot>();
    [SerializeField] private RouletteSpinSettings _spinSettings = new RouletteSpinSettings();

    // 룰렛 칸 목록 (읽기 전용)
    public IReadOnlyList<RouletteSlot> Slots => _slots;

    // 회전 연출 설정
    public RouletteSpinSettings SpinSettings => _spinSettings;
}
