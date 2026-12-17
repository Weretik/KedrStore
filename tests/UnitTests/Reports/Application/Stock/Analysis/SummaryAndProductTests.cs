using Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;
using Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;
using static UnitTests.Reports.Application.Stock.Analysis.StockSet;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>Spec reports/003 S-20 «Склад: підсумок» and S-21 the product block.</summary>
public sealed class SummaryAndProductTests
{
    private static StockSet Store()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Keep("slow", M(2026, 1), M(2026, 12), 10).Sell("slow", M(2026, 5), 1, 10)
            .Keep("year", M(2026, 1), M(2026, 12), 20)
            .SellUnknown("Невідомий товар", M(2026, 12), 2, 8);
        for (var month = 1; month <= 12; month++)
            set.Sell("year", M(2026, month), 1, 3)
                .Sell("under", M(2026, month), month == 11 ? 2 : 6, month == 11 ? 2 : 6)
                .Move("under", M(2026, month), 6, 6, 6, month >= 11 ? 0 : 6);
        return set;
    }

    [Fact]
    public void Summary_FillsTilesSeriesGroupsActionsAndTops()
    {
        var result = SummaryCalculator.Build(Store().Scope());

        Assert.Equal((160m, 30m), (result.Tiles.Stock.Dollars, result.Tiles.Stock.Pieces));
        Assert.Equal((1, 100m), (result.Tiles.Slow.Count, result.Tiles.Slow.Dollars));
        Assert.True(result.Tiles.Slow.IsWindowHighest);
        Assert.Equal((1, 4m, 3.67m), (result.Tiles.Underbought.Count, result.Tiles.Underbought.Pieces,
            result.Tiles.Underbought.Dollars));
        Assert.Equal(12, result.Series.Count);
        Assert.Equal(100m, result.Series[0].StockPercent);
        Assert.Contains(result.Actions, action => action is { Kind: "slowMonths", Count: 1, Example: "Товар slow" });
        Assert.Contains(result.Actions, action => action is { Kind: "namesWithoutCode", Count: 1, Dollars: 8m });
        Assert.Contains(result.Actions, action => action.Kind == "underbought");
        Assert.Equal("slow", Assert.Single(result.Top.Slow).Code);
        Assert.Equal("Ручки", Assert.Single(result.Groups).Group);
    }

    [Theory]
    [InlineData("slow", "slow", "offer")]
    [InlineData("year", "overYear", "doNotBuy")]
    [InlineData("under", "underbought", "keepMinimum")]
    public void Product_StatusAndRecommendation(string code, string status, string recommendation)
    {
        var scope = Store().Scope();

        var result = StockProductCalculator.Build(scope, scope.Data.Products[code], []);

        Assert.Equal((status, recommendation), (result.Status, result.Recommendation.Kind));
        Assert.Equal(24, result.Months.Count);
    }

    [Fact]
    public void Product_DoNotBuy_UntilTheCoverEnds_AndAtMostThreeMonthsNext()
    {
        var scope = Store().Scope();

        var result = StockProductCalculator.Build(scope, scope.Data.Products["year"], []);

        Assert.Equal((M(2028, 8), 3m), (result.Recommendation.Until, result.Recommendation.Quantity));
        Assert.Equal(6m, StockProductCalculator.Build(scope, scope.Data.Products["under"], []).Recommendation.Quantity);
    }
}
