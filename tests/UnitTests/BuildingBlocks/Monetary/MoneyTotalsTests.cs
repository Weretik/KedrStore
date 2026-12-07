using BuildingBlocks.Domain.Monetary;
using UnitTests.BuildingBlocks.Results;
using static UnitTests.BuildingBlocks.Monetary.MoneyTests;

namespace UnitTests.BuildingBlocks.Monetary;

/// <summary>Spec sales/010 R-08: totals are kept per currency, hryvnias first, and are never added together.</summary>
public sealed class MoneyTotalsTests
{
    [Fact]
    public void Sum_KeepsOneTotalPerCurrency_HryvniasFirst()
    {
        var totals = DomainAssert.Succeeds(MoneyTotals.Sum([Usd(10m), Uah(100m), Usd(2.5m), Uah(1m)]));

        Assert.Equal([Uah(101m), Usd(12.5m)], totals.Amounts);
        Assert.Equal(Usd(12.5m), totals.For(CurrencyCode.Usd));
    }

    [Fact]
    public void For_IsZeroForAMissingCurrency()
    {
        var totals = DomainAssert.Succeeds(MoneyTotals.Sum([Usd(10m)]));

        Assert.Equal([Usd(10m)], totals.Amounts);
        Assert.Equal(Uah(0m), totals.For(CurrencyCode.Uah));
    }

    [Fact]
    public void Sum_ReportsAnOverflow()
        => Assert.Equal("Money.Overflow",
            DomainAssert.Fails(MoneyTotals.Sum([Uah(decimal.MaxValue), Uah(decimal.MaxValue)])).Code);
}
