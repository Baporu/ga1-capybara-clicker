using System;

// 이메일: 이름@도메인.끝 꼴이어야 한다.
// 비밀번호: 8~30자. 영문과 숫자가 하나 이상씩 있어야 한다.
public class Account
{
    private static readonly ISpecification<string> EmailSpecification = new EmailFormatSpecification();
    private static readonly ISpecification<string> PasswordSpecification = new PasswordFormatSpecification();

    public string Email { get; }
    public string Password { get; }


    public Account(string email, string password)
    {
        // 이메일이 비어 있으면 만들 수 없다.
        if (email == null)
        {
            throw new ArgumentNullException(nameof(email), "이메일이 비어 있습니다.");
        }

        // 앞뒤 공백을 지우고 소문자로 맞춘다.
        string trimmedEmail = email.Trim();
        string normalizedEmail = trimmedEmail.ToLowerInvariant();

        // 이메일 명세를 지키지 않으면 막는다.
        if (!EmailSpecification.IsSatisfiedBy(normalizedEmail))
        {
            throw new ArgumentException(EmailSpecification.ErrorMessage, nameof(email));
        }

        // 비밀번호가 비어 있으면 막는다.
        if (password == null)
        {
            throw new ArgumentNullException(nameof(password), "비밀번호가 비어 있습니다.");
        }

        // 비밀번호 명세를 지키지 않으면 막는다.
        if (!PasswordSpecification.IsSatisfiedBy(password))
        {
            throw new ArgumentException(PasswordSpecification.ErrorMessage, nameof(password));
        }

        Email = normalizedEmail;
        Password = password;
    }
}