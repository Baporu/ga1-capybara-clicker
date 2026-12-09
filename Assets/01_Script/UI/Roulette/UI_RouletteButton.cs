using UnityEngine;
using UnityEngine.UI;

// HUD의 룰렛 버튼을 누르면 룰렛 창을 열고, 남은 횟수가 있을 때만 RedDot을 켜는 UI 클래스.
public class UI_RouletteButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_RoulettePopup _popup;
    [SerializeField] private GameObject _redDot;


    private void Awake()
    {
        // 버튼 클릭에 창 열기를 연결한다.
        _button.onClick.AddListener(OnClick);
    }

    private void Start()
    {
        // 1단계: 룰렛 상태가 바뀌면 RedDot을 다시 그리도록 구독한다.
        RouletteManager.Instance.OnRouletteChanged += OnRouletteChanged;

        // 2단계: 시작할 때 현재 상태를 한 번 그린다.
        RefreshRedDot();
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= OnRouletteChanged;
        }
    }

    private void OnRouletteChanged(IReadOnlyRoulette roulette)
    {
        // 룰렛 상태가 바뀌었으니 RedDot을 다시 그린다.
        RefreshRedDot();
    }

    private void RefreshRedDot()
    {
        // 남은 횟수가 1 이상이면 켜고 0이면 끈다.
        int remaining = RouletteManager.Instance.GetRemainingCount();
        _redDot.SetActive(remaining >= 1);
    }

    private void OnClick()
    {
        // 룰렛 창을 켠다. 켜질 때 창이 스스로 다시 그린다.
        _popup.gameObject.SetActive(true);
    }
}
