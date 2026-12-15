using System;
using System.Security.Cryptography;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 계정을 PlayerPrefs에 저장해 기기 안에서 가입과 로그인을 처리하는 인증 서비스. 비밀번호는 소금을 섞어 해시로만 저장한다
public class LocalAuthService : IAuthService
{
    private const string KeyPrefix = "Account_";
    private const string SaltSuffix = "_Salt";
    private const string HashSuffix = "_Hash";
    private const int SaltSize = 16;


    public UniTask<AuthResult> Login(Account account)
    {
        // 1단계: 가입된 이메일인지 확인한다
        string saltKey = GetSaltKey(account.Email);
        string hashKey = GetHashKey(account.Email);
        if (!PlayerPrefs.HasKey(hashKey))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.AccountNotFound));
        }

        // 2단계: 저장된 소금으로 입력한 비밀번호의 해시를 만들어 저장된 해시와 비교한다
        string salt = PlayerPrefs.GetString(saltKey, string.Empty);
        string savedHash = PlayerPrefs.GetString(hashKey, string.Empty);
        string inputHash = ComputeHash(salt, account.Password);
        if (inputHash != savedHash)
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.WrongPassword));
        }

        // 3단계: 성공을 돌려준다
        return UniTask.FromResult(new AuthResult(true, null));
    }

    public UniTask<AuthResult> Register(Account account)
    {
        // 1단계: 이미 가입된 이메일이면 실패한다
        string saltKey = GetSaltKey(account.Email);
        string hashKey = GetHashKey(account.Email);
        if (PlayerPrefs.HasKey(hashKey))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.EmailAlreadyExists));
        }

        // 2단계: 새 소금을 만들고 비밀번호를 해시로 바꾼다
        string salt = CreateSalt();
        string hash = ComputeHash(salt, account.Password);

        // 3단계: 소금과 해시를 저장하고 성공을 돌려준다
        PlayerPrefs.SetString(saltKey, salt);
        PlayerPrefs.SetString(hashKey, hash);
        PlayerPrefs.Save();
        return UniTask.FromResult(new AuthResult(true, null));
    }

    public void Logout()
    {
        // 로그인 상태를 따로 들고 있지 않으므로 할 일이 없다. 가입 정보는 지우지 않는다.
    }

    // 계정별 소금 저장 키를 만드는 유일한 곳
    private static string GetSaltKey(string email)
    {
        return KeyPrefix + email + SaltSuffix;
    }

    // 계정별 해시 저장 키를 만드는 유일한 곳
    private static string GetHashKey(string email)
    {
        return KeyPrefix + email + HashSuffix;
    }

    // 무작위 소금을 만들어 문자열로 돌려준다
    private static string CreateSalt()
    {
        // 1단계: 무작위 바이트를 채운다
        byte[] bytes = new byte[SaltSize];
        using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
        {
            generator.GetBytes(bytes);
        }

        // 2단계: 저장하기 쉽게 문자열로 바꾼다
        return Convert.ToBase64String(bytes);
    }

    // 소금과 비밀번호를 이어 SHA-256 해시를 만들어 문자열로 돌려준다
    private static string ComputeHash(string salt, string password)
    {
        // 1단계: 소금과 비밀번호를 바이트로 바꾼다
        string combined = salt + password;
        byte[] input = Encoding.UTF8.GetBytes(combined);

        // 2단계: 해시를 계산한다
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(input);

            // 3단계: 저장하기 쉽게 문자열로 바꾼다
            return Convert.ToBase64String(hash);
        }
    }
}