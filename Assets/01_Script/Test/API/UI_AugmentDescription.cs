using TMPro;
using UnityEngine;

// 증강을 눌렀을 때 그 증강의 설명을 보여주는 텍스트 (태그와 변수는 가공 없이 그대로 보여준다)
public class UI_AugmentDescription : MonoBehaviour
{
    [SerializeField] private UI_AugmentList _list;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private string _placeholder = "증강을 누르면 설명이 표시됩니다.";


    private void Start()
    {
        // 처음에는 안내 문구를 보여주고, 증강이 선택될 때마다 설명으로 바꾼다.
        _text.text = _placeholder;
        _list.OnAugmentSelected += Show;
    }

    private void OnDestroy()
    {
        // 구독을 해제한다.
        if (_list != null)
        {
            _list.OnAugmentSelected -= Show;
        }
    }

    private void Show(AugmentTooltipEntry entry)
    {
        // 선택된 증강의 설명을 그대로 넣는다.
        _text.text = entry.text;
    }
}
