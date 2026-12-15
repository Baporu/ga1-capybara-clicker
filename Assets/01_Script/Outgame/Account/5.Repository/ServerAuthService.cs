using Cysharp.Threading.Tasks;
using UnityEngine;

public class ServerAuthService : IAuthService
{
    private class AccountData
    {
        public string email;
        public string password;

        public AccountData(string email, string password)
        {
            this.email = email;
            this.password = password;
        }
    }

    public async UniTask<AuthResult> Login(Account account)
    {
        AccountData accountData = new AccountData(account.Email, account.Password);
        string data = JsonUtility.ToJson(accountData);

        ServerResponse response = await ServerApi.PostAsync("/auth/login", data);

        if (response.IsSuccess)
        {
            return new AuthResult(response.IsSuccess, null);
        }

        if (response.StatusCode == 401)
        {
            // 현재 가입 시도 -> 로그인 순서이므로 비밀번호 오류밖에 나올 수 없음
            return new AuthResult(false, AuthFailReason.WrongPassword);
        }

        // 여기까지 왔으면 의미 불명의 오류
        return new AuthResult(false, null);
    }

    public async UniTask<AuthResult> Register(Account account)
    {
        AccountData accountData = new AccountData(account.Email, account.Password);
        string data = JsonUtility.ToJson(accountData);

        ServerResponse response = await ServerApi.PostAsync("/auth/register", data);

        if (response.IsSuccess)
        {
            return new AuthResult(response.IsSuccess, null);
        }

        // 중복 계정인 경우에는 로그인 시도
        if (response.StatusCode == 400)
        {
            return await Login(account);
        }

        return new AuthResult(false, null);
    }

    public void Logout()
    {
        throw new System.NotImplementedException();
    }
}