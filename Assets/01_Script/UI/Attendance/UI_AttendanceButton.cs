using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼을 누르면 출석 창을 열고, 게임 씬에 들어올 때 받을 보상이 있으면 창을 한 번 자동으로 여는 UI 클래스.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_AttendancePopup _popup;

    // 오늘 수령할 수 있는지 묻는 출석 수령 유스케이스
    private ClaimAttendanceUseCase _claimUseCase;


    private void Awake()
    {
        // 수령 유스케이스를 만든다.
        _claimUseCase = new ClaimAttendanceUseCase();

        // 버튼 클릭에 창 열기를 연결한다.
        _button.onClick.AddListener(OnClick);
    }

    private void Start()
    {
        // 1단계: 게임 씬에 들어올 때 한 번만 오늘 수령할 수 있는지 묻는다.
        if (!_claimUseCase.CanExecute())
        {
            return;
        }

        // 2단계: 받을 보상이 있으면 출석 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        _popup.gameObject.SetActive(true);
    }

    private void OnClick()
    {
        // 출석 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        _popup.gameObject.SetActive(true);
    }
}
