using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;


    private void Start()
    {
        // 재화 변경 이벤트를 구독한다.
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;

        // 시작 시 모든 종류의 현재 값을 한 번 표시한다.
        for (int i = 0; i < (int)CurrencyType.Count; i++)
        {
            CurrencyType type = (CurrencyType)i;
            Currency balance = CurrencyManager.Instance.Get(type);
            Refresh(balance);
        }
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
        }
    }

    private void Refresh(Currency balance)
    {
        // 넘겨받은 잔액을 글자로 바꿔 해당 텍스트에 표시한다.
        string text = balance.ToFormattedString();

        switch (balance.Type)
        {
            case CurrencyType.Gold:
                _goldText.text = text;
                break;
            case CurrencyType.Gem:
                _gemText.text = text;
                break;
        }
    }
}