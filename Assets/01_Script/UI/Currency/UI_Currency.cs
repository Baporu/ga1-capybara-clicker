using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;

    // 표시를 잠시 붙잡아 둘지 여부. true이면 재화가 바뀌어도 글자를 바꾸지 않는다
    private bool _isHeld;


    private void Start()
    {
        // 재화 변경 이벤트를 구독한다.
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;

        // 시작 시 모든 종류의 현재 값을 한 번 표시한다.
        RefreshAll();
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
        }
    }

    // 재화가 바뀌어도 글자를 바꾸지 않도록 표시를 붙잡는다. 연출이 끝나면 ReleaseDisplay로 풀어야 한다
    public void HoldDisplay()
    {
        _isHeld = true;
    }

    // 표시를 풀고 지금 잔액으로 모든 종류를 다시 그린다
    public void ReleaseDisplay()
    {
        // 1단계: 표시를 푼다.
        _isHeld = false;

        // 2단계: 매니저가 이미 사라졌으면 그릴 수 없으니 끝낸다.
        if (CurrencyManager.Instance == null)
        {
            return;
        }

        // 3단계: 모든 종류의 현재 잔액을 다시 그린다.
        RefreshAll();
    }

    // 모든 종류의 현재 잔액을 읽어 표시한다
    private void RefreshAll()
    {
        for (int i = 0; i < (int)CurrencyType.Count; i++)
        {
            CurrencyType type = (CurrencyType)i;
            Currency balance = CurrencyManager.Instance.Get(type);
            Refresh(balance);
        }
    }

    private void Refresh(Currency balance)
    {
        // 표시를 붙잡고 있으면 글자를 바꾸지 않는다.
        if (_isHeld)
        {
            return;
        }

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
