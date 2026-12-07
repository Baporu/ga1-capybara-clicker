using System;

// 재화 종류와 금액을 한 값으로 묶는 불변 값 객체. 종류와 금액이 모두 같으면 같은 값으로 본다.
public readonly struct Currency : IEquatable<Currency>
{
    public CurrencyType Type { get; }
    public double Amount { get; }

    public bool IsZero => Amount == 0;


    public Currency(CurrencyType type, double amount)
    {
        // 1단계: Count나 정의되지 않은 종류는 막는다
        bool isDefined = Enum.IsDefined(typeof(CurrencyType), type);
        if (!isDefined || type == CurrencyType.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(type), "유효하지 않은 CurrencyType입니다.");
        }

        // 2단계: NaN과 무한대는 막는다
        if (double.IsNaN(amount) || double.IsInfinity(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "금액은 유한한 수여야 합니다.");
        }

        // 3단계: 음수는 막는다
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "금액은 음수일 수 없습니다.");
        }

        // 4단계: 검증을 통과한 값만 저장한다 (-0은 0으로 정규화)
        Type = type;
        Amount = amount == 0 ? 0 : amount;
    }

    // 같은 종류끼리 더한다
    public Currency Add(Currency other)
    {
        // 1단계: 종류가 같은지 확인한다
        EnsureSameType(other);

        // 2단계: 금액을 더해 새 값을 만든다
        return new Currency(Type, Amount + other.Amount);
    }

    // 같은 종류끼리 뺀다. 결과가 음수면 0에서 멈춘다
    public Currency Subtract(Currency other)
    {
        // 1단계: 종류가 같은지 확인한다
        EnsureSameType(other);

        // 2단계: 뺀 결과가 음수면 0으로 맞춘다
        double result = Amount - other.Amount;
        if (result < 0)
        {
            result = 0;
        }

        // 3단계: 새 값을 만든다
        return new Currency(Type, result);
    }

    // 배율을 곱한다. 결과가 음수·NaN·무한대면 생성자에서 예외가 난다
    public Currency Multiply(double multiplier)
    {
        // 1단계: 금액에 배율을 곱한 새 값을 만든다
        return new Currency(Type, Amount * multiplier);
    }

    // 화면에 적는 글자. 금액을 1.50K, 2.30M처럼 줄여 적는다
    public string ToFormattedString()
    {
        // 1단계: 금액을 줄인 글자로 바꿔 돌려준다
        return Amount.ToFormattedString();
    }

    public bool Equals(Currency other)
    {
        return Type == other.Type && Amount == other.Amount;
    }

    public override bool Equals(object obj)
    {
        return obj is Currency other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Type, Amount);
    }

    public override string ToString()
    {
        return ToFormattedString();
    }

    public static Currency operator +(Currency left, Currency right)
    {
        return left.Add(right);
    }

    public static Currency operator -(Currency left, Currency right)
    {
        return left.Subtract(right);
    }

    public static Currency operator *(Currency currency, double multiplier)
    {
        return currency.Multiply(multiplier);
    }

    public static Currency operator *(double multiplier, Currency currency)
    {
        return currency.Multiply(multiplier);
    }

    public static bool operator ==(Currency left, Currency right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Currency left, Currency right)
    {
        return !left.Equals(right);
    }

    public static bool operator <(Currency left, Currency right)
    {
        left.EnsureSameType(right);
        return left.Amount < right.Amount;
    }

    public static bool operator >(Currency left, Currency right)
    {
        left.EnsureSameType(right);
        return left.Amount > right.Amount;
    }

    public static bool operator <=(Currency left, Currency right)
    {
        left.EnsureSameType(right);
        return left.Amount <= right.Amount;
    }

    public static bool operator >=(Currency left, Currency right)
    {
        left.EnsureSameType(right);
        return left.Amount >= right.Amount;
    }

    // 종류가 다르면 InvalidOperationException을 던진다
    private void EnsureSameType(Currency other)
    {
        if (Type != other.Type)
        {
            throw new InvalidOperationException("서로 다른 종류의 재화는 계산하거나 비교할 수 없습니다.");
        }
    }
}
