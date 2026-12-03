using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;


    private void Start()
    {
        // 재화 변경 이벤트를 구독한다.
        GameManager.Instance.OnCurrencyChanged += Refresh;

        // 시작 시 현재 값을 한 번 표시한다.
        Refresh();
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌을 수 있으니 확인 후 구독을 해제한다.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnCurrencyChanged -= Refresh;
        }
    }

    private void Refresh()
    {
        _goldText.text = GameManager.Instance.Gold.ToFormattedString();
        _gemText.text = GameManager.Instance.Gem.ToFormattedString();
    }
}