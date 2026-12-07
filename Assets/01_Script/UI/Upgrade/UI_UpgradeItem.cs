using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 업그레이드 패널의 한 줄을 그리는 UI 클래스. 정해진 종류의 레벨·이름·설명·비용을 보여준다.
public class UI_UpgradeItem : MonoBehaviour
{
    // 최대 레벨일 때 비용 자리에 적는 글
    private const string MaxCostText = "MAX";

    [SerializeField] private UpgradeType _type;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _costText;
    [SerializeField] private Button _buyButton;

    // 구매 규칙을 맡는 유스케이스
    private PurchaseUpgradeUseCase _purchaseUseCase;


    private void Start()
    {
        // 구매 유스케이스를 만든다.
        _purchaseUseCase = new PurchaseUpgradeUseCase();

        // 업그레이드 변경 이벤트를 구독한다.
        UpgradeManager.Instance.OnUpgradeChanged += OnUpgradeChanged;

        // 재화 변경 이벤트를 구독한다. 골드가 모이면 버튼이 켜져야 한다.
        CurrencyManager.Instance.OnCurrencyChanged += OnCurrencyChanged;

        // 구매 버튼 클릭에 핸들러를 연결한다.
        _buyButton.onClick.AddListener(OnBuyButtonClicked);

        // 시작 시 현재 상태를 한 번 그린다.
        IReadOnlyUpgrade upgrade = UpgradeManager.Instance.Get(_type);
        Refresh(upgrade);
    }

    private void OnUpgradeChanged(IReadOnlyUpgrade upgrade)
    {
        // 다른 종류의 변경이면 무시한다.
        if (upgrade.Type != _type)
        {
            return;
        }

        // 내 종류가 바뀌었으면 다시 그린다.
        Refresh(upgrade);
    }

    private void OnCurrencyChanged(Currency balance)
    {
        // 잔액이 바뀌면 살 수 있는지가 달라질 수 있으니 내 종류를 다시 그린다.
        IReadOnlyUpgrade upgrade = UpgradeManager.Instance.Get(_type);
        Refresh(upgrade);
    }

    private void Refresh(IReadOnlyUpgrade upgrade)
    {
        // 0단계: 유스케이스가 살 수 있다고 할 때만 구매 버튼을 켠다.
        _buyButton.interactable = _purchaseUseCase.CanExecute(_type);

        // 1단계: 레벨과 이름을 적는다.
        UpgradeSpec spec = upgrade.Spec;
        _levelText.text = $"Lv.{upgrade.Level}";
        _nameText.text = upgrade.Spec.Name;

        // 2단계: 설명 형식의 {0}에 지금 효과를 넣어 적는다.
        string effect = upgrade.Effect.ToFormattedString();
        _descriptionText.text = string.Format(spec.DescriptionFormat, effect);

        // 3단계: 최대 레벨이면 MAX, 아니면 다음 레벨 비용을 적는다.
        if (upgrade.IsMaxLevel)
        {
            _costText.text = MaxCostText;
            return;
        }

        Currency cost = upgrade.Cost;
        _costText.text = cost.ToFormattedString();
    }

    private void OnBuyButtonClicked()
    {
        // 구매를 유스케이스에 맡긴다. 성공하면 업그레이드·재화 이벤트로 다시 그려진다.
        _purchaseUseCase.Execute(_type);
    }
}
