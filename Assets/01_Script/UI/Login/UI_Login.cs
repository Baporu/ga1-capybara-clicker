using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로그인 화면(UI_Login 프리팹)의 입력 칸과 안내 글, 로그인 버튼을 들고 있고 성공하면 로딩 화면을 보이며 GameScene을 여는 UI 클래스
public class UI_Login : MonoBehaviour
{
    private const string GameSceneName = "GameScene";

    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _loginButton;

    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private GameObject _loadingPanel;
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;

    // 가입과 로그인을 처리하는 유스케이스
    private readonly LoginOrRegisterUseCase _loginOrRegister = new LoginOrRegisterUseCase();

    // 씬을 불러오는 중인지 나타낸다. 중복 로드를 막는다.
    private bool _isLoading;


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

    private async void OnLoginButtonClicked()
    {
        // 0단계: 이미 씬을 불러오는 중이면 무시한다.
        if (_isLoading)
        {
            return;
        }

        // 1단계: 두 칸의 글자를 유스케이스에 넘겨 가입과 로그인을 처리한다.
        string email = _emailInput.text;
        string password = _passwordInput.text;
        AuthResult result = await _loginOrRegister.Execute(email, password);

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

        // 4단계: 로딩 화면을 보이며 GameScene을 불러온다.
        _isLoading = true;
        StartCoroutine(LoadGameSceneRoutine());
    }

    // 로그인 화면을 끄고 로딩 화면을 켠 뒤 GameScene을 비동기로 불러오며 진행률을 보인다.
    private IEnumerator LoadGameSceneRoutine()
    {
        // 1단계: 패널을 바꾸고 진행률을 0으로 맞춘다.
        _loginPanel.SetActive(false);
        _loadingPanel.SetActive(true);
        UpdateProgress(0f);

        // 2단계: GameScene을 비동기로 불러오기 시작한다.
        AsyncOperation operation = SceneManager.LoadSceneAsync(GameSceneName);

        // 3단계: 불러오는 동안 매 프레임 진행률을 보인다. (allowSceneActivation이 true이면 isDone까지 계속)
        while (!operation.isDone)
        {
            // progress는 0~0.9까지만 차므로 0~1로 바꾼다.
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            UpdateProgress(progress);
            yield return null;
        }

        // 4단계: 끝났을 때 100%로 맞춘다.
        UpdateProgress(1f);
    }

    // 슬라이더와 「72%」 같은 글자로 진행률을 보인다.
    private void UpdateProgress(float progress)
    {
        _progressSlider.value = progress;
        int percent = Mathf.RoundToInt(progress * 100f);
        _progressText.text = $"{percent}%";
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
