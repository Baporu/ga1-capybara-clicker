using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 증강 목록의 한 줄. 아이콘·이름·설명을 보여준다.
public class UI_AugmentItem : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _descriptionText;


    public void Setup(AugmentTooltipEntry entry)
    {
        // 1. 이름과 설명을 가공 없이 그대로 넣는다.
        _nameText.text = entry.nameKo;
        _descriptionText.text = entry.text;

        // 2. 아이콘은 받을 때까지 숨긴다.
        _icon.enabled = false;
    }

    public void SetIcon(Sprite sprite)
    {
        // 받은 아이콘을 넣고 보이게 한다.
        _icon.sprite = sprite;
        _icon.enabled = true;
    }
}
