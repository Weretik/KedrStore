using Reports.Application.Features.StockAnalysis.Shared.Rules;
using static UnitTests.Reports.Application.Stock.Analysis.StockSet;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>Spec reports/003 notation, S-7 price, S-11 «під замовлення» and the choice of `M` (S-23).</summary>
public sealed class StockRulesTests
{
    [Fact]
    public void Average_CountsUnstoredMonthsAsZero_AndStockNeverGoesBelowZero()
    {
        var scope = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Sell("1", M(2026, 12), 6, 60).Sell("1", M(2026, 9), 6, 60)
            .Move("1", M(2026, 12), 0, 0, 0, -3)
            .Scope();
        var series = scope.Data.Products["1"];

        Assert.Equal(1m, scope.Average(series));
        Assert.Equal(2m, scope.Average(series, 6));
        Assert.Equal(0m, scope.Stock(series));
    }

    [Fact]
    public void Price_UsesTwelveMonths_ThenTwentyFour_ElseNone()
    {
        var scope = new StockSet().Stored(M(2025, 1), M(2026, 12))
            .Sell("1", M(2026, 6), 2, 30).Sell("1", M(2026, 7), 1, 0).Sell("1", M(2025, 3), 10, 50)
            .Sell("2", M(2025, 3), 4, 20)
            .Sell("3", M(2026, 6), 5, 0)
            .Keep("1", M(2026, 12), M(2026, 12), 1).Keep("2", M(2026, 12), M(2026, 12), 1)
            .Keep("3", M(2026, 12), M(2026, 12), 1)
            .Scope();

        Assert.Equal(15m, scope.Price(scope.Data.Products["1"]));
        Assert.Equal(5m, scope.Price(scope.Data.Products["2"]));
        Assert.Null(scope.Price(scope.Data.Products["3"]));
        Assert.Equal(0m, scope.Money(scope.Data.Products["3"], 10));
    }

    [Fact]
    public void MonthsWithoutSales_CountsBackFromM()
    {
        var scope = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Sell("1", M(2026, 8), 1, 1).Sell("2", M(2026, 12), 1, 1).Keep("3", M(2026, 1), M(2026, 12), 5)
            .Scope();

        Assert.Equal(4, StockRules.MonthsWithoutSales(scope.Data.Products["1"], scope.Month));
        Assert.Equal(0, StockRules.MonthsWithoutSales(scope.Data.Products["2"], scope.Month));
        Assert.Equal(12, StockRules.MonthsWithoutSales(scope.Data.Products["3"], scope.Month));
    }

    [Fact]
    public void ToOrder_InEqualsOutInMostActiveMonths_AndTheStockStaysTiny()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12));
        for (var month = 1; month <= 8; month++)
        {
            set.Move("order", M(2026, month), 0, 20, 20, 0);
            set.Move("stock", M(2026, month), 50, 20, 20, 50);
        }

        set.Move("few", M(2026, 1), 0, 5, 5, 0);
        var scope = set.Scope();

        Assert.True(scope.IsToOrder(scope.Data.Products["order"]));
        Assert.False(scope.IsToOrder(scope.Data.Products["stock"]));
        Assert.False(scope.IsToOrder(scope.Data.Products["few"]));
    }

    [Fact]
    public void Scope_DefaultsToTheNewestWholeMonth_TakesARunningOne_AndRefusesAMissingMonth()
    {
        var data = new StockSet().Stored(M(2026, 1), M(2026, 11)).Running(M(2026, 12), 17)
            .Keep("1", M(2026, 1), M(2026, 12), 1).Build();

        var chosen = StockScope.For(data, null);

        Assert.Equal(M(2026, 11), chosen.Value.MonthDate);
        Assert.Equal(11, chosen.Value.Window.Count);
        var running = StockScope.For(data, new DateOnly(2026, 12, 5));
        Assert.Equal(M(2026, 12), running.Value.MonthDate);
        Assert.Equal(12, running.Value.Window.Count);
        Assert.Equal(StockScope.NotStored, StockScope.For(data, M(2025, 5)).Errors.Single());
        Assert.Equal(StockScope.NothingStored, StockScope.For(new StockSet().Build(), null).Errors.Single());
        Assert.Equal(M(2026, 11), StockScope.ForTarget(data, M(2027, 1)).Value.MonthDate);
    }
}
