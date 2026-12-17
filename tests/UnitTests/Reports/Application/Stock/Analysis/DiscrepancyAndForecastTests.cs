using Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;
using Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;
using Reports.Application.Features.StockAnalysis.Shared.Rules;
using static UnitTests.Reports.Application.Stock.Analysis.StockSet;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>Spec reports/003 S-15 «Розбіжності», S-16 seasonality and S-17 «Що закупити».</summary>
public sealed class DiscrepancyAndForecastTests
{
    [Fact]
    public void Discrepancies_ListBothDirectionsWithReasons()
    {
        var scope = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Move("x", M(2026, 12), 20, 0, 10, 10).Sell("x", M(2026, 12), 4, 8)
            .Sell("y", M(2026, 11), 5, 5)
            .Move("z", M(2026, 10), 60, 0, 60, 0)
            .Move("ok", M(2026, 12), 5, 0, 3, 2).Sell("ok", M(2026, 12), 3, 3)
            .Scope();

        var result = DiscrepanciesCalculator.Build(scope, new GetStockDiscrepanciesQuery());

        Assert.Equal(3, result.Total);
        var x = result.Rows.Single(row => row.Code == "x");
        Assert.Equal((6m, 12m, "moreOut", "moreOut"), (x.Difference, x.Dollars, x.Direction, x.Reason));
        Assert.Equal("soldWithoutOut", result.Rows.Single(row => row.Code == "y").Reason);
        Assert.Equal("bigOutWithoutSale", result.Rows.Single(row => row.Code == "z").Reason);
        Assert.Equal((2, 1), (result.Cards.MoreOut.Count, result.Cards.MoreSold.Count));
        Assert.Equal(1, result.ByMonth.Single(month => month.Month == M(2026, 12)).Count);
        var moreSold = DiscrepanciesCalculator.Build(scope,
            new GetStockDiscrepanciesQuery(Direction: DiscrepancyDirection.MoreSold));
        Assert.Equal("y", Assert.Single(moreSold.Rows).Code);
        Assert.Equal(DiscrepancyReason.MoreSold, DiscrepancyRules.Reason(3, 5, -2));
    }

    [Fact]
    public void Seasonality_AveragesEachCalendarMonthOverItsYears()
    {
        var data = new StockSet()
            .SellUnknown("Щось", M(2025, 1), 1, 100).SellUnknown("Щось", M(2026, 1), 1, 300)
            .SellUnknown("Щось", M(2026, 2), 1, 100)
            .Build();

        var season = SeasonIndex.Build(data);

        Assert.Equal(1.33m, season.Index[0]);
        Assert.Equal(0.67m, season.Index[1]);
        Assert.Equal(1m, season.Index[5]);
        Assert.Equal([2025, 2026], season.Years.Select(year => year.Year));
        Assert.Equal(300m, season.Years[1].Dollars[0]);
        Assert.Null(season.Years[0].Dollars[1]);
    }

    [Fact]
    public void Forecast_BuysForTheMonthAfterTheNewestWholeMonth_AgainstTheRunningStock()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 11)).Running(M(2026, 12), 17)
            .Move("f", M(2026, 11), 9, 0, 6, 3).Move("f", M(2026, 12), 3, 0, 1, 2)
            .Move("little", M(2026, 11), 0, 1, 1, 0).Sell("little", M(2026, 11), 1, 1);
        for (var month = 1; month <= 11; month++)
            set.Sell("f", M(2026, month), 6, 6);
        var data = set.Build();
        var scope = StockScope.ForTarget(data, null).Value;

        var result = ForecastCalculator.Build(scope, new GetStockForecastQuery());

        Assert.Equal((M(2026, 12), M(2026, 11), new DateOnly(2026, 12, 17)),
            (result.TargetMonth, result.BaseMonth, result.StockDate));
        var row = Assert.Single(result.Rows);
        Assert.Equal(("f", 2m, 5.5m, 4m, 4m), (row.Code, row.StockNow, row.AveragePerMonth, row.Buy, row.BuyDollars));
        Assert.Equal(3, row.Forecast.Count);
        var three = ForecastCalculator.Build(scope, new GetStockForecastQuery(Cover: 3));
        // The forecast follows the median month 6 (R-23), not the average 5.5: Dec index 1.00, Jan and Feb 0.99
        // because «little» sold in Nov: 6 + 5.94 + 5.94 − 2.
        var bought = Assert.Single(three.Rows);
        Assert.Equal((16m, 6m), (bought.Buy, bought.MedianPerMonth));
    }
}
