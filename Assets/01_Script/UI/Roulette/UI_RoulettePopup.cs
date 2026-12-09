using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 창을 그리는 UI 클래스. 켜질 때 6칸과 남은 횟수를 다시 그리고, 돌리기를 누르면 휠을 돌려 당첨 칸 중앙에 멈춘 뒤 안내 글자를 띄운다.
public class UI_RoulettePopup : MonoBehaviour
{
    private const string GoldName = "골드";
    private const string GemName = "젬";
    private const string ExhaustedMessage = "오늘은 모두 사용했어요. 내일 다시 돌릴 수 있어요.";
    private const float FullTurn = 360f;

    [SerializeField] private Button _spinButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private RectTransform _wheel;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private TextMeshProUGUI _remainingText;
    [SerializeField] private TextMeshProUGUI[] _amountTexts;
    [SerializeField] private Image[] _iconImages;
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private Sprite _gemSprite;
    [SerializeField] private UI_Currency _currencyDisplay;

    // 룰렛 돌리기 순서를 맡는 유스케이스
    private SpinRouletteUseCase _spinUseCase;

    // 지금 휠이 시계 방향으로 돈 각도 (0 이상 360 미만, 멈춘 자리)
    private double _wheelAngle;

    // 회전 연출이 진행 중인지 여부
    private bool _isSpinning;

    // 진행 중인 회전 연출
    private Sequence _spinSequence;

    // 회전이 끝날 때 보여 줄 획득 안내 글자
    private string _gainMessage;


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
        // 1단계: 진행 중인 회전 연출을 멈춘다.
        KillSpin();

        // 2단계: 회전 중에 꺼졌으면 붙잡아 둔 HUD 재화 표시를 풀어 준다.
        if (_isSpinning)
        {
            _isSpinning = false;
            _currencyDisplay.ReleaseDisplay();
        }

        // 3단계: 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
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
        // 1단계: 휠을 0°로 돌려놓고 버튼을 사용할 수 있게 한다.
        _wheelAngle = 0;
        ApplyWheelAngle(0);
        _closeButton.interactable = true;

        // 2단계: 룰렛 상태를 읽는다.
        IReadOnlyRoulette roulette = RouletteManager.Instance.Get();

        // 3단계: 칸마다 아이콘과 수량을 그린다.
        for (int i = 0; i < Roulette.SlotCount; i++)
        {
            Currency reward = roulette.GetReward(i);
            _iconImages[i].sprite = GetIcon(reward.Type);
            _amountTexts[i].text = reward.ToFormattedString();
        }

        // 4단계: 남은 횟수와 돌리기 버튼을 그린다.
        RefreshRemaining();

        // 5단계: 횟수를 모두 썼으면 소진 안내를, 아니면 빈 글자를 띄운다.
        bool canSpin = _spinUseCase.CanExecute();
        _messageText.text = canSpin ? string.Empty : ExhaustedMessage;
    }

    // 남은 횟수 글자를 그리고 횟수가 남았고 돌고 있지 않을 때만 돌리기 버튼을 켠다
    private void RefreshRemaining()
    {
        // 1단계: 남은 횟수를 읽어 글자로 만든다.
        int remaining = RouletteManager.Instance.GetRemainingCount();
        _remainingText.text = $"남은 횟수 {remaining}/{Roulette.DailyMaxCount}";

        // 2단계: 돌릴 수 있고 돌고 있지 않을 때만 돌리기 버튼을 켠다.
        bool canSpin = _spinUseCase.CanExecute();
        _spinButton.interactable = canSpin && !_isSpinning;
    }

    private void OnSpinButtonClicked()
    {
        // 1단계: 이미 돌고 있으면 아무것도 하지 않는다.
        if (_isSpinning)
        {
            return;
        }

        // 2단계: 결과가 정해지는 순간 HUD 재화가 먼저 오르지 않도록 표시를 붙잡고, 돌고 있는 상태로 바꾼다.
        _currencyDisplay.HoldDisplay();
        _isSpinning = true;

        // 3단계: 돌리기를 유스케이스에 맡긴다. 실패하면 표시를 풀고 소진 안내를 띄운 뒤 끝낸다.
        if (!_spinUseCase.Execute(out RouletteSpinResult result))
        {
            _isSpinning = false;
            _currencyDisplay.ReleaseDisplay();
            _messageText.text = ExhaustedMessage;
            RefreshRemaining();
            return;
        }

        // 4단계: 회전 중에는 두 버튼을 잠그고 안내 글자를 비운다.
        _spinButton.interactable = false;
        _closeButton.interactable = false;
        _messageText.text = string.Empty;

        // 5단계: 멈춘 뒤에 띄울 획득 안내를 미리 만들어 둔다.
        string currencyName = GetCurrencyName(result.Reward.Type);
        string amountText = result.Reward.ToFormattedString();
        _gainMessage = $"{currencyName} {amountText}을(를) 획득했어요!";

        // 6단계: 당첨 칸 중앙에 멈추는 회전 계획을 만들어 재생한다.
        PlaySpin(result.SlotIndex);
    }

    // 현재 각도에서 slotIndex번 칸 중앙까지 등속 후 감속하며 휠을 돌린다
    private void PlaySpin(int slotIndex)
    {
        // 1단계: 회전 연출 설정을 읽어 회전 계획을 만든다.
        RouletteSpinSettings settings = RouletteManager.Instance.GetSpinSettings();
        RouletteSpinPlan plan = RouletteSpinPlan.Create(
            _wheelAngle,
            slotIndex,
            settings.ConstantDuration,
            settings.DecelerationDuration,
            settings.MinTotalAngle);

        // 2단계: 등속 구간과 감속 구간의 각도를 float로 옮긴다.
        float startAngle = (float)_wheelAngle;
        float constantAngle = (float)plan.ConstantAngle;
        float decelerationAngle = (float)plan.DecelerationAngle;
        float constantDuration = (float)plan.ConstantDuration;
        float decelerationDuration = (float)plan.DecelerationDuration;

        // 3단계: 등속(Linear) 구간 뒤에 감속(OutQuad) 구간을 이어 재생한다.
        KillSpin();
        _spinSequence = DOTween.Sequence();
        _spinSequence.Append(
            DOTween.To(() => 0f, value => ApplyWheelAngle(startAngle + value), constantAngle, constantDuration)
                .SetEase(Ease.Linear));
        _spinSequence.Append(
            DOTween.To(() => 0f, value => ApplyWheelAngle(startAngle + constantAngle + value), decelerationAngle, decelerationDuration)
                .SetEase(Ease.OutQuad));
        _spinSequence.SetLink(gameObject);

        // 4단계: 끝나면 멈춘 칸의 정확한 각도로 맞추고 마무리한다.
        _spinSequence.OnComplete(() => OnSpinFinished(slotIndex));
    }

    // 회전이 끝났을 때 휠을 정확한 각도로 맞추고 안내 글자와 버튼, HUD 재화 표시를 되돌린다
    private void OnSpinFinished(int slotIndex)
    {
        // 1단계: 멈춘 각도를 당첨 칸의 정확한 각도로 맞춘다.
        _wheelAngle = RouletteSpinPlan.GetStopAngle(slotIndex);
        ApplyWheelAngle((float)_wheelAngle);

        // 2단계: 돌고 있는 상태를 끝낸다.
        _isSpinning = false;

        // 3단계: 획득 안내를 띄우고 닫기 버튼과 돌리기 버튼을 되돌린다.
        _messageText.text = _gainMessage;
        _closeButton.interactable = true;
        RefreshRemaining();

        // 4단계: 붙잡아 둔 HUD 재화 표시를 풀어 올라간 재화를 보여 준다.
        _currencyDisplay.ReleaseDisplay();
    }

    // 휠을 시계 방향으로 angle도 돈 모습으로 그린다 (Unity의 z 회전은 반시계 방향이 +라서 부호를 뒤집는다)
    private void ApplyWheelAngle(float angle)
    {
        float wrapped = Mathf.Repeat(angle, FullTurn);
        _wheel.localRotation = Quaternion.Euler(0f, 0f, -wrapped);
    }

    // 진행 중인 회전 연출이 있으면 멈추고 지운다
    private void KillSpin()
    {
        if (_spinSequence != null && _spinSequence.IsActive())
        {
            _spinSequence.Kill();
        }

        _spinSequence = null;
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
