using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼을 누르면 출석 창을 여는 UI 클래스.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_AttendancePopup _popup;


    private void Awake()
    {
        // 버튼 클릭에 창 열기를 연결한다.
        _button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        // 출석 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        _popup.gameObject.SetActive(true);
    }
}
