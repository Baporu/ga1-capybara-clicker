using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출석 창의 칸 하나를 그리는 UI 클래스. 일차, 보상 수량과 아이콘, 체크와 강조를 보여준다.
// 프리팹의 Day는 넘친 글자를 Amount로 보내는 Linked 텍스트라서, Day 한 곳에 두 줄을 쓰면 둘째 줄이 Amount에 보인다.
public class UI_AttendanceSlot : MonoBehaviour
{
    [SerializeField] private TMP_Text _dayText;
    [SerializeField] private Image _coinImage;
    [SerializeField] private GameObject _check;
    [SerializeField] private GameObject _highlight;
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private Sprite _gemSprite;


    public void Set(int day, Currency reward, bool isChecked, bool isHighlighted)
    {
        // 1단계: 첫 줄에 일차, 둘째 줄에 +수량을 적는다. 둘째 줄은 Linked로 Amount에 넘어가 보인다.
        string amount = reward.ToFormattedString();
        _dayText.text = $"{day}일차\n+{amount}";

        // 2단계: 보상 종류에 맞는 아이콘을 넣는다.
        _coinImage.sprite = reward.Type == CurrencyType.Gem ? _gemSprite : _goldSprite;

        // 3단계: 프리팹 샘플(Slot1의 받은 칸 모양)에 남은 흐린 색을 지우고 아이콘을 또렷하게 한다.
        Color coinColor = _coinImage.color;
        coinColor.a = 1f;
        _coinImage.color = coinColor;

        // 4단계: 체크와 강조를 켜고 끈다.
        _check.SetActive(isChecked);
        _highlight.SetActive(isHighlighted);
    }
}
