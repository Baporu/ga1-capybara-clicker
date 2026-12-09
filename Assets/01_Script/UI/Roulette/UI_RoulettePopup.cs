using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 창을 그리는 UI 클래스. 켜질 때 6칸을 다시 그리고, 돌리기·닫기 버튼을 받아 획득 안내를 띄운다.
public class UI_RoulettePopup : MonoBehaviour
{
    private const string GoldName = "골드";
    private const string GemName = "젬";

    [SerializeField] private Button _spinButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _messageText;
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
        // 창이 켜질 때마다 현재 상태를 다시 그린다.
        Refresh();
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

        // 3단계: 안내 글자를 비운다.
        _messageText.text = string.Empty;
    }

    private void OnSpinButtonClicked()
    {
        // 1단계: 돌리기를 유스케이스에 맡긴다. 실패하면 아무것도 바꾸지 않는다.
        if (!_spinUseCase.Execute(out RouletteSpinResult result))
        {
            return;
        }

        // 2단계: 받은 보상을 안내 글자로 띄운다.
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
