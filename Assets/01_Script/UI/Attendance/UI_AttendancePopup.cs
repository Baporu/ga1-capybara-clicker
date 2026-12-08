using UnityEngine;
using UnityEngine.UI;

// 출석 창을 그리는 UI 클래스. 켜질 때마다 7칸을 다시 그리고 닫기 버튼으로 꺼진다.
public class UI_AttendancePopup : MonoBehaviour
{
    // 이슈 1에서 강조하는 칸. 칸 표시 계산은 이슈 2에서 Attendance로 옮긴다
    private const int HighlightedDay = 1;

    [SerializeField] private UI_AttendanceSlot[] _slots;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _claimButton;
    [SerializeField] private GameObject _messageText;


    private void Awake()
    {
        // 닫기 버튼에 창 닫기를 연결한다.
        _closeButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        // 창이 켜질 때마다 현재 상태를 다시 그린다.
        Refresh();
    }

    private void Refresh()
    {
        // 1단계: 출석 상태를 읽는다.
        IReadOnlyAttendance attendance = AttendanceManager.Instance.Get();

        // 2단계: 칸마다 일차와 보상을 그린다. 이슈 1에서는 체크를 모두 끄고 1일차만 강조한다.
        for (int i = 0; i < _slots.Length; i++)
        {
            int day = i + 1;
            Currency reward = attendance.GetReward(day);
            bool isChecked = false;
            bool isHighlighted = day == HighlightedDay;
            _slots[i].Set(day, reward, isChecked, isHighlighted);
        }

        // 3단계: 아직 수령할 수 없으므로 수령 버튼을 끄고 안내 문구를 숨긴다.
        _claimButton.interactable = false;
        _messageText.SetActive(false);
    }

    private void Close()
    {
        // 창을 끈다.
        gameObject.SetActive(false);
    }
}
