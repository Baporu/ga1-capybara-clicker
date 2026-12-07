using NUnit.Framework;

public class FirstTest
{
    [Test]
    public void 숫자1_더하기_숫자1은_2이다()
    {
        int number1 = 1;
        int number2 = 1;

        int result = number1 + number2;

        Assert.IsTrue(result == 2);
        Assert.That(result, Is.EqualTo(2));
    }
}