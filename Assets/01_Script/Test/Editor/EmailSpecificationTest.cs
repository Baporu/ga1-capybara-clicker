using NUnit.Framework;

// 이메일 명세가 「이름@도메인.끝」 꼴대로 답하는지 확인하는 테스트.
public class EmailSpecificationTest
{
    [Test]
    public void 맞는_꼴이면_통과한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 맞는 꼴의 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy("capy@example.com");

        // 확인: 통과해야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 대문자가_섞이면_통과한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 대문자가 섞인 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy("Capy@Example.COM");

        // 확인: 소문자 변환은 Account가 하므로 명세는 통과시켜야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 앞뒤에_공백이_있으면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 앞뒤에 공백이 있는 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy(" capy@example.com ");

        // 확인: 공백 제거는 Account가 하므로 명세는 통과시키지 않아야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 골뱅이가_없으면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: @가 없는 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy("capyexample.com");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 도메인에_점이_없으면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 도메인에 점이 없는 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy("capy@example");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 공백이_들어_있으면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 가운데에 공백이 든 이메일을 묻는다.
        bool result = spec.IsSatisfiedBy("ca py@example.com");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void null이면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: null을 묻는다.
        bool result = spec.IsSatisfiedBy(null);

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 빈_글자면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        EmailFormatSpecification spec = new EmailFormatSpecification();

        // 실행: 빈 글자를 묻는다.
        bool result = spec.IsSatisfiedBy(string.Empty);

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }
}
