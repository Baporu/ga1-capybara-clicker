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
        string email = _emailInput.text;
        string password = _passwordInput.text;

        Account account = new Account(email, password);

        // 가입 로직이 UI에 있어서 책임에 안 맞다고 생각한다면 use-case로 빼기
        // 먼저 가입을 해본다. 처음 쓰는 이메일이면 여기서 가입과 로그인이 함께 끝난다.
        AuthResult result = AccountManager.Instance.Register(account);
        if (result.FailReason == AuthFailReason.EmailAlreadyExists)
        {
            // 이미 가입된 이메일이면 같은 Account로 로그인한다.
            result = AccountManager.Instance.Login(account);
        }

        if (result.IsSuccess)
        {
            Debug.Log("로그인 성공!");
        }
    }
}