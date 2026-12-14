using Betty.SharedKernel;

namespace Betty.Tests.SharedKernel;

public sealed class MoneyTests
{
    [Fact]
    public void Currency_IsNormalisedToUpperCase() =>
        Assert.Equal("USD", new Money(1m, "usd").Currency);

    [Fact]
    public void Negative_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new Money(-0.01m, "USD"));

    [Theory]
    [InlineData(1.001)]
    [InlineData(0.005)]
    public void ExcessPrecision_IsRejected(double amount) =>
        Assert.Throws<ArgumentException>(() => new Money((decimal)amount, "USD"));

    [Fact]
    public void Zero_IsAllowed() => Assert.True(Money.Zero("USD").IsZero);

    [Fact]
    public void TryCreate_ReturnsFalseInsteadOfThrowing()
    {
        Assert.False(Money.TryCreate(-1m, "USD", 2, out var money));
        Assert.Null(money);
        Assert.True(Money.TryCreate(1.25m, "USD", 2, out money));
        Assert.Equal(1.25m, money!.Amount);
    }

    [Fact]
    public void AddAndSubtract_UseExactDecimalArithmetic()
    {
        var result = new Money(0.1m, "USD").Add(new Money(0.2m, "USD"));
        Assert.Equal(0.3m, result.Amount);
        Assert.Equal(0.1m, result.Subtract(new Money(0.2m, "USD")).Amount);
    }

    [Fact]
    public void Arithmetic_AcrossCurrencies_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => new Money(1m, "USD").Add(new Money(1m, "CAD")));
        Assert.Throws<InvalidOperationException>(() => new Money(1m, "USD").Subtract(new Money(1m, "CAD")));
    }

    [Fact]
    public void Subtract_BelowZero_IsRejected() =>
        Assert.Throws<InvalidOperationException>(() => new Money(1m, "USD").Subtract(new Money(2m, "USD")));

    [Fact]
    public void Equality_IsByValue() =>
        Assert.Equal(new Money(5m, "usd"), new Money(5.00m, "USD"));
}
