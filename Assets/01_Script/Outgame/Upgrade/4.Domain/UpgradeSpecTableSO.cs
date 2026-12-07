using System.Collections.Generic;
using UnityEngine;


// UpgradeSpec 목록을 들고 있는 ScriptableObject. Create 메뉴에서 에셋을 만든다.
[CreateAssetMenu(fileName = "UpgradeSpecTable", menuName = "CapybaraClicker/Upgrade Spec Table")]
public class UpgradeSpecTableSO : ScriptableObject
{
    [SerializeField] private List<UpgradeSpec> _specs = new List<UpgradeSpec>();

    // 업그레이드 기획 값 목록 (읽기 전용)
    public IReadOnlyList<UpgradeSpec> Specs => _specs;
}
