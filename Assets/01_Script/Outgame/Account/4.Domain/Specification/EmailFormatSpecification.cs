using System.Text.RegularExpressions;

// 이메일이 「이름@도메인.끝」 꼴인지 확인하는 명세
public class EmailFormatSpecification : ISpecification<string>
{
    // 「이름@도메인.끝」 꼴: 공백과 @가 없는 이름, 점으로 이어진 도메인.
    private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    public string ErrorMessage => "이메일은 「이름@도메인.끝」 꼴이어야 합니다.";


    public bool IsSatisfiedBy(string candidate)
    {
        // 비어 있으면 꼴을 갖출 수 없다.
        if (candidate == null)
        {
            return false;
        }

        // 정해진 꼴과 맞는지 본다.
        return EmailPattern.IsMatch(candidate);
    }
}
