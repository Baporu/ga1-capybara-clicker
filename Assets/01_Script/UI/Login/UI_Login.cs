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

    // 가입과 로그인을 처리하는 유스케이스
    private readonly LoginOrRegisterUseCase _loginOrRegister = new LoginOrRegisterUseCase();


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
        // 1단계: 두 칸의 글자를 유스케이스에 넘겨 가입과 로그인을 처리한다.
        string email = _emailInput.text;
        string password = _passwordInput.text;
        AuthResult result = _loginOrRegister.Execute(email, password);

        // 2단계: 실패하면 이유를 안내 글에 보여 준다.
        if (!result.IsSuccess)
        {
            _messageText.text = GetFailMessage(result.FailReason);
            return;
        }

        // 3단계: 성공하면 안내 글과 Console에 남긴다.
        string message = $"로그인 성공! {AccountManager.Instance.Email}";
        _messageText.text = message;
        Debug.Log(message);
    }

    // 실패 이유를 한국어 안내 글로 바꾼다.
    private static string GetFailMessage(AuthFailReason? reason)
    {
        switch (reason)
        {
            case AuthFailReason.EmailAlreadyExists:
                return "이미 가입된 이메일입니다.";
            case AuthFailReason.AccountNotFound:
                return "가입되지 않은 계정입니다.";
            case AuthFailReason.WrongPassword:
                return "비밀번호가 맞지 않습니다.";
            default:
                return "알 수 없는 이유로 실패했습니다.";
        }
    }
}
