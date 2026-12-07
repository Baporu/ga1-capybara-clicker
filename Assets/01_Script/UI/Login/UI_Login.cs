using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 로그인 화면(UI_Login 프리팹)의 입력 칸과 안내 글, 로그인 버튼을 들고 있는 UI 클래스
public class UI_Login : MonoBehaviour
{
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _loginButton;


    private void Start()
    {
        // 안내 글을 비워 둔다.
        _messageText.text = string.Empty;

        // 로그인 버튼 클릭 이벤트를 구독한다.
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void OnDestroy()
    {
        // 로그인 버튼 클릭 이벤트 구독을 해제한다.
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private void OnLoginButtonClicked()
    {
        // 로그인 버튼을 눌렀을 때 하는 일은 나중에 만든다.
        Debug.Log("로그인 버튼 클릭");
    }
}