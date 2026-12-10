using UnityEngine;
using UnityEngine.UI;

// 출석 창을 그리는 UI 클래스. 켜질 때와 출석 상태가 바뀔 때 7칸을 다시 그리고, 수령·닫기 버튼을 받는다.
public class UI_AttendancePopup : MonoBehaviour
{
    [SerializeField] private UI_AttendanceSlot[] _slots;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _claimButton;
    [SerializeField] private GameObject _messageText;

    // 출석 수령 순서를 맡는 유스케이스
    private ClaimAttendanceUseCase _claimUseCase;


    private void Awake()
    {
        // 수령 유스케이스를 만든다.
        _claimUseCase = new ClaimAttendanceUseCase();

        // 닫기 버튼에 창 닫기를, 수령 버튼에 수령을 연결한다.
        _closeButton.onClick.AddListener(Close);
        _claimButton.onClick.AddListener(OnClaimButtonClicked);

        // 출석 상태가 바뀌면 다시 그리도록 구독한다.
        AttendanceManager.Instance.OnAttendanceChanged += OnAttendanceChanged;
    }

    private void OnEnable()
    {
        // 창이 켜질 때마다 현재 상태를 다시 그린다.
        Refresh();
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceChanged -= OnAttendanceChanged;
        }
    }

    private void OnAttendanceChanged(IReadOnlyAttendance attendance)
    {
        // 출석 상태가 바뀌었으니 다시 그린다.
        Refresh();
    }

    private void Refresh()
    {
        // 1단계: 출석 상태를 읽는다. 보상 표를 아직 받지 못했으면 수령을 막고 그리지 않는다.
        AttendanceManager manager = AttendanceManager.Instance;
        IReadOnlyAttendance attendance = manager.Get();
        if (attendance == null)
        {
            _claimButton.interactable = false;
            _messageText.SetActive(false);
            return;
        }

        // 2단계: 강조할 칸을 읽는다.
        int? highlightedDay = manager.GetHighlightedDay();

        // 3단계: 칸마다 일차, 보상, 받은 칸 체크, 강조를 그린다.
        for (int i = 0; i < _slots.Length; i++)
        {
            int day = i + 1;
            Currency reward = attendance.GetReward(day);
            bool isChecked = manager.IsDayClaimed(day);
            bool isHighlighted = day == highlightedDay;
            _slots[i].Set(day, reward, isChecked, isHighlighted);
        }

        // 4단계: 오늘 수령할 수 있을 때만 수령 버튼을 켜고 안내 문구를 보인다.
        bool canClaim = _claimUseCase.CanExecute();
        _claimButton.interactable = canClaim;
        _messageText.SetActive(canClaim);
    }

    private void OnClaimButtonClicked()
    {
        // 수령을 유스케이스에 맡긴다. 성공하면 출석·재화 이벤트로 다시 그려진다.
        _claimUseCase.Execute();
    }

    private void Close()
    {
        // 창을 끈다.
        gameObject.SetActive(false);
    }
}
