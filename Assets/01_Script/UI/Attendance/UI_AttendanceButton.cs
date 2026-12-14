using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼을 누르면 출석 창을 열고, 출석 상태를 불러왔을 때 받을 보상이 있으면 창을 한 번 자동으로 여는 UI 클래스.
// 출석 상태를 불러오기 전에는 버튼을 비활성화한다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_AttendancePopup _popup;

    // 오늘 수령할 수 있는지 묻는 출석 수령 유스케이스
    private ClaimAttendanceUseCase _claimUseCase;

    // 불러온 뒤의 처리를 이미 했는지 여부
    private bool _isReady;


    private void Awake()
    {
        // 1단계: 수령 유스케이스를 만든다.
        _claimUseCase = new ClaimAttendanceUseCase();

        // 2단계: 출석 상태를 불러오기 전까지 버튼을 비활성화하고, 클릭에 창 열기를 연결한다.
        _button.interactable = false;
        _button.onClick.AddListener(OnClick);

        // 3단계: 출석 상태를 불러오면 알려 달라고 구독한다.
        AttendanceManager.Instance.OnAttendanceLoaded += OnAttendanceLoaded;
    }

    private void Start()
    {
        // 구독하기 전에 이미 불러왔다면 지금 처리한다.
        if (AttendanceManager.Instance.IsLoaded)
        {
            Ready();
        }
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceLoaded -= OnAttendanceLoaded;
        }
    }

    private void OnAttendanceLoaded(IReadOnlyAttendance attendance)
    {
        // 출석 상태를 불러왔으니 버튼을 켜고 자동 열기를 판단한다.
        Ready();
    }

    private void Ready()
    {
        // 1단계: 이미 처리했으면 다시 하지 않는다.
        if (_isReady)
        {
            return;
        }

        _isReady = true;

        // 2단계: 버튼을 활성화한다.
        _button.interactable = true;

        // 3단계: 오늘 받을 보상이 있으면 출석 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        if (_claimUseCase.CanExecute())
        {
            _popup.gameObject.SetActive(true);
        }
    }

    private void OnClick()
    {
        // 출석 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        _popup.gameObject.SetActive(true);
    }
}
