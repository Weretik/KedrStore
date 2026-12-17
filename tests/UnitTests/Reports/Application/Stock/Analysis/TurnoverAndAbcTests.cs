using Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;
using Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;
using static UnitTests.Reports.Application.Stock.Analysis.StockSet;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>Spec reports/003 S-18 «Оборотність» and S-19 importance × stability.</summary>
public sealed class TurnoverAndAbcTests
{
    [Fact]
    public void Turnover_GivesTheStoreAndEachGroupMonthsOfStock()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Keep("r", M(2026, 12), M(2026, 12), 12, "Ручки")
            .Keep("p", M(2026, 12), M(2026, 12), 2, "Петлі");
        for (var month = 1; month <= 12; month++)
            set.Sell("r", M(2026, month), 1, 1).Sell("p", M(2026, month), 2, 2);

        var result = TurnoverCalculator.Build(set.Scope(), new GetStockTurnoverQuery());

        Assert.Equal((14m, 3m, 4.7m, 142m),
            (result.Store.StockDollars, result.Store.SalesPerMonth, result.Store.Months, result.Store.Days));
        Assert.Equal(["Ручки", "Петлі"], result.Groups.Select(group => group.Group));
        Assert.Equal((12m, 1m), (result.Groups[0].MonthsOfCover, result.Groups[1].MonthsOfCover));
        Assert.Equal((1, 12m), (result.SlowGroups.Count, result.SlowGroups.StockDollars));
        Assert.Equal("Ручки", result.Slowest!.Group);
    }

    [Fact]
    public void Abc_ClassesByTwelveMonthsOfDollars_AndStabilityByZeroMonthsAndVariation()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12)).Sell("b", M(2026, 12), 3, 22.5m);
        for (var month = 1; month <= 12; month++)
            set.Sell("a", M(2026, month), 1, 10).Sell("c", M(2026, month), month % 2 == 0 ? 10 : 1, 0.625m);

        var result = StockAbcCalculator.Build(set.Scope(), new GetStockAbcQuery());

        Assert.Equal(150m, result.TotalDollars);
        Assert.Equal([("a", "A", "even"), ("b", "B", "rare"), ("c", "C", "jumps")],
            result.Rows.Select(row => (row.Code, row.Class, row.Stability)));
        Assert.Equal(9, result.Matrix.Count);
        Assert.Equal(80m, result.Matrix.Single(cell => cell is { Class: "A", Stability: "even" }).Share);
        var rare = StockAbcCalculator.Build(set.Scope(), new GetStockAbcQuery(Stability: Stability.Rare));
        Assert.Equal("b", Assert.Single(rare.Rows).Code);
    }
}
