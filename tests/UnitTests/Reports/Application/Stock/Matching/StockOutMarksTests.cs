using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;
using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace UnitTests.Reports.Application.Stock.Matching;

/// <summary>Spec reports/001 R-22: «на складі був нуль» on a sagging product.</summary>
public sealed class StockOutMarksTests
{
    private static readonly CodeResolver Resolver = new(
        new Dictionary<string, ManualCode>(),
        new Dictionary<string, string>(),
        new Dictionary<string, string> { ["ручка r01"] = "7319", ["петля 100*75"] = "912", ["замок z"] = "40" });

    [Fact]
    public void MarksAProduct_WhoseStockStartedOrEndedAtZero()
    {
        var marks = StockOutMarks.Create(Resolver,
            [new MonthStock("7319", 5m, 0m), new MonthStock("912", 0m, 12m), new MonthStock("40", 3m, 2m)]);

        Assert.True(marks.WasOut("ручка r01 (шт.)"));
        Assert.True(marks.WasOut("петля 100*75"));
        Assert.False(marks.WasOut("замок z"));
        Assert.False(marks.WasOut("невідомий товар"));
    }

    [Fact]
    public void None_MarksNothing() => Assert.False(StockOutMarks.None.WasOut("ручка r01"));
}
