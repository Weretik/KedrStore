using BuildingBlocks.Domain.Monetary;
using UnitTests.BuildingBlocks.Results;

namespace UnitTests.BuildingBlocks.Monetary;

/// <summary>Spec sales/010 R-08: money never mixes currencies and never overflows silently.</summary>
public sealed class MoneyTests
{
    [Theory]
    [InlineData("UAH", "UAH")]
    [InlineData(" usd ", "USD")]
    public void CurrencyCode_AcceptsTheSupportedCodes(string input, string expected)
        => Assert.Equal(expected, DomainAssert.Succeeds(CurrencyCode.Create(input)).Value);

    [Theory]
    [InlineData(null, "Money.Currency.Required")]
    [InlineData("  ", "Money.Currency.Required")]
    [InlineData("EUR", "Money.Currency.NotSupported")]
    public void CurrencyCode_RefusesOtherInput(string? input, string code)
        => Assert.Equal(code, DomainAssert.Fails(CurrencyCode.Create(input)).Code);

    [Fact]
    public void CurrencyCode_HasASymbolAndPutsHryvniasFirst()
    {
        Assert.Equal(("₴", "$"), (CurrencyCode.Uah.Symbol, CurrencyCode.Usd.Symbol));
        Assert.True(CurrencyCode.Uah.SortOrder < CurrencyCode.Usd.SortOrder);
    }

    [Fact]
    public void Add_SumsTheSameCurrency()
    {
        var sum = DomainAssert.Succeeds(Usd(12.5m).Add(Usd(0.25m)));

        Assert.Equal(Usd(12.75m), sum);
    }

    [Fact]
    public void Add_RefusesAnotherCurrency()
        => Assert.Equal("Money.Currency.Mismatch", DomainAssert.Fails(Usd(1m).Add(Uah(1m))).Code);

    [Fact]
    public void Add_ReportsAnOverflowInsteadOfThrowing()
        => Assert.Equal("Money.Overflow", DomainAssert.Fails(Uah(decimal.MaxValue).Add(Uah(1m))).Code);

    [Fact]
    public void Multiply_ReportsAnOverflowInsteadOfThrowing()
    {
        Assert.Equal(Uah(30m), DomainAssert.Succeeds(Uah(10m).Multiply(3)));
        Assert.Equal("Money.Overflow", DomainAssert.Fails(Uah(decimal.MaxValue).Multiply(2)).Code);
    }

    [Fact]
    public void Create_RefusesTheDefaultCurrency()
        => Assert.Equal("Money.Currency.Required", DomainAssert.Fails(Money.Create(1m, default)).Code);

    internal static Money Uah(decimal amount) => Money.Create(amount, CurrencyCode.Uah).Value;

    internal static Money Usd(decimal amount) => Money.Create(amount, CurrencyCode.Usd).Value;
}
