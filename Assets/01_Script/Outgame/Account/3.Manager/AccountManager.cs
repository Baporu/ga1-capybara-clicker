using Cysharp.Threading.Tasks;

// 인증 서비스로 가입과 로그인을 맡기고, 로그인한 계정의 이메일을 들고 있는 싱글톤 클래스.
public class AccountManager : SingletonBehaviour<AccountManager>
{
    // 가입과 로그인을 맡는 인증 서비스.
    private IAuthService _authService;

    // 로그인한 계정의 이메일. 로그인 전에는 null이다.
    public string Email { get; private set; }

    public bool IsLoggedIn => Email != null;

    protected override void Awake()
    {
        // 싱글톤 등록을 먼저 마친다.
        base.Awake();

        // 씬이 바뀌어도 로그인 정보가 남도록 이 오브젝트를 파괴하지 않는다.
        DontDestroyOnLoad(gameObject);

        // 인증 서비스를 만든다.
        _authService = new ServerAuthService();
    }

    public async UniTask<AuthResult> Login(Account account)
    {
        // 인증 서비스에 로그인을 맡긴다.
        AuthResult result = await _authService.Login(account);

        // 성공하면 그 계정의 이메일을 들고 있는다.
        if (result.IsSuccess)
        {
            Email = account.Email;
        }

        // 결과를 그대로 돌려준다.
        return result;
    }

    public async UniTask<AuthResult> Register(Account account)
    {
        // 인증 서비스에 가입을 맡긴다.
        AuthResult result = await _authService.Register(account);

        // 성공하면 그 계정의 이메일을 들고 있는다.
        if (result.IsSuccess)
        {
            Email = account.Email;
        }

        // 결과를 그대로 돌려준다.
        return result;
    }

    public void Logout()
    {
        // 인증 서비스에 로그아웃을 맡긴다.
        _authService.Logout();

        // 들고 있던 이메일을 비운다.
        Email = null;
    }
}