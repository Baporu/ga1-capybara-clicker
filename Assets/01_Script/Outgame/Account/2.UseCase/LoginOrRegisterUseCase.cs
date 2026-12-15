using Cysharp.Threading.Tasks;

// 먼저 가입을 해 보고, 이미 가입된 이메일이면 로그인하는 유스케이스
public class LoginOrRegisterUseCase
{
    public async UniTask<AuthResult> Execute(string email, string password)
    {
        // 1단계: 입력한 글자로 계정을 만든다.
        Account account = new Account(email, password);

        // 2단계: 먼저 가입을 해 본다. 처음 쓰는 이메일이면 여기서 가입과 로그인이 함께 끝난다.
        AuthResult result = await AccountManager.Instance.Register(account);

        // 3단계: 이미 가입된 이메일이면 같은 계정으로 로그인한다.
        if (result.FailReason == AuthFailReason.EmailAlreadyExists)
        {
            result = await AccountManager.Instance.Login(account);
        }

        // 4단계: 결과를 돌려준다.
        return result;
    }
}