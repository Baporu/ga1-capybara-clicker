using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 창을 그리는 UI 클래스. 켜질 때 6칸과 남은 횟수를 다시 그리고, 돌리기·닫기 버튼을 받아 안내 글자를 띄운다.
public class UI_RoulettePopup : MonoBehaviour
{
    private const string GoldName = "골드";
    private const string GemName = "젬";
    private const string ExhaustedMessage = "오늘은 모두 사용했어요. 내일 다시 돌릴 수 있어요.";

    [SerializeField] private Button _spinButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private TextMeshProUGUI _remainingText;
    [SerializeField] private TextMeshProUGUI[] _amountTexts;
    [SerializeField] private Image[] _iconImages;
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private Sprite _gemSprite;

    // 룰렛 돌리기 순서를 맡는 유스케이스
    private SpinRouletteUseCase _spinUseCase;


    private void Awake()
    {
        // 돌리기 유스케이스를 만든다.
        _spinUseCase = new SpinRouletteUseCase();

        // 돌리기 버튼에 돌리기를, 닫기 버튼에 창 닫기를 연결한다.
        _spinButton.onClick.AddListener(OnSpinButtonClicked);
        _closeButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        // 1단계: 창이 켜질 때마다 현재 상태를 다시 그린다.
        Refresh();

        // 2단계: 룰렛 상태가 바뀌면 남은 횟수를 다시 그리도록 구독한다.
        RouletteManager.Instance.OnRouletteChanged += OnRouletteChanged;
    }

    private void OnDisable()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= OnRouletteChanged;
        }
    }

    private void OnRouletteChanged(IReadOnlyRoulette roulette)
    {
        // 룰렛 상태가 바뀌었으니 남은 횟수와 돌리기 버튼을 다시 그린다. 안내 글자는 건드리지 않는다.
        RefreshRemaining();
    }

    private void Refresh()
    {
        // 1단계: 룰렛 상태를 읽는다.
        IReadOnlyRoulette roulette = RouletteManager.Instance.Get();

        // 2단계: 칸마다 아이콘과 수량을 그린다.
        for (int i = 0; i < Roulette.SlotCount; i++)
        {
            Currency reward = roulette.GetReward(i);
            _iconImages[i].sprite = GetIcon(reward.Type);
            _amountTexts[i].text = reward.ToFormattedString();
        }

        // 3단계: 남은 횟수와 돌리기 버튼을 그린다.
        RefreshRemaining();

        // 4단계: 횟수를 모두 썼으면 소진 안내를, 아니면 빈 글자를 띄운다.
        bool canSpin = _spinUseCase.CanExecute();
        _messageText.text = canSpin ? string.Empty : ExhaustedMessage;
    }

    // 남은 횟수 글자를 그리고 횟수가 남았을 때만 돌리기 버튼을 켠다
    private void RefreshRemaining()
    {
        // 1단계: 남은 횟수를 읽어 글자로 만든다.
        int remaining = RouletteManager.Instance.GetRemainingCount();
        _remainingText.text = $"남은 횟수 {remaining}/{Roulette.DailyMaxCount}";

        // 2단계: 돌릴 수 있을 때만 돌리기 버튼을 켠다.
        _spinButton.interactable = _spinUseCase.CanExecute();
    }

    private void OnSpinButtonClicked()
    {
        // 1단계: 돌리기를 유스케이스에 맡긴다. 실패하면 소진 안내를 띄우고 끝낸다.
        if (!_spinUseCase.Execute(out RouletteSpinResult result))
        {
            _messageText.text = ExhaustedMessage;
            return;
        }

        // 2단계: 받은 보상을 안내 글자로 띄운다. 마지막 횟수여도 획득 안내를 먼저 보여 준다.
        string currencyName = GetCurrencyName(result.Reward.Type);
        string amountText = result.Reward.ToFormattedString();
        _messageText.text = $"{currencyName} {amountText}을(를) 획득했어요!";
    }

    private void Close()
    {
        // 창을 끈다.
        gameObject.SetActive(false);
    }

    // 재화 종류에 맞는 아이콘 스프라이트를 돌려준다
    private Sprite GetIcon(CurrencyType type)
    {
        return type == CurrencyType.Gold ? _goldSprite : _gemSprite;
    }

    // 재화 종류의 화면 이름을 돌려준다
    private string GetCurrencyName(CurrencyType type)
    {
        return type == CurrencyType.Gold ? GoldName : GemName;
    }
}
