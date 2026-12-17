using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace UnitTests.Reports.Application.Stock.Matching;

/// <summary>Spec reports/003 S-6: the order a sales name gets its 1C code in.</summary>
public sealed class CodeResolverTests
{
    private static readonly IReadOnlyDictionary<string, string> Movement =
        new Dictionary<string, string> { ["ручка r01"] = "7319", ["петля 100*75"] = "912" };

    [Fact]
    public void ManualLinkWins_ThenProductLink_ThenTheSameMovementName()
    {
        var resolver = new CodeResolver(
            new Dictionary<string, ManualCode> { ["ручка r01"] = new("5000", false) },
            new Dictionary<string, string> { ["ручка r01"] = "6000", ["петля 100*75"] = "6001" },
            Movement);

        Assert.Equal(("5000", CodeSource.Manual), resolver.Resolve("ручка r01"));
        Assert.Equal(("6001", CodeSource.NameLink), resolver.Resolve("петля 100*75"));
    }

    [Fact]
    public void MovementName_MatchesWithoutTheUnit_AndNotProductHasNoCode()
    {
        var resolver = new CodeResolver(
            new Dictionary<string, ManualCode> { ["доставка"] = new(null, true) },
            new Dictionary<string, string>(), Movement);

        Assert.Equal(("7319", CodeSource.Movement), resolver.Resolve("ручка r01 (шт.)"));
        Assert.Equal((null, CodeSource.NotProduct), resolver.Resolve("доставка"));
        Assert.Equal((null, CodeSource.None), resolver.Resolve("невідомий товар"));
        Assert.Equal("ручка r01", CodeResolver.MatchKey("  Ручка   R01 (шт.) "));
    }

    [Fact]
    public void Builder_SumsResolvedSalesIntoTheCode_AndListsTheRest()
    {
        var month = new DateOnly(2026, 11, 1);
        var data = StockDataBuilder.Build(
            [new StockMonthInfo(month, month, month.AddMonths(1).AddDays(-1), false)],
            [new SalesMonthInfo(month, true)],
            [new StockRowRecord(month, "7319", "Ручка R01 (шт.)", "Ручки", 0, 10, 4, 6)],
            [
                new SalesNameSum("ручка r01", month, "Ручка R01", 3, 30, 3),
                new SalesNameSum("ручка r01 sn", month, "Ручка R01 SN", 1, 0, 0),
                new SalesNameSum("невідома", month, "Невідома", 2, 20, 2),
                new SalesNameSum("доставка", month, "Доставка", 1, 5, 1),
            ],
            new Dictionary<string, ManualCode> { ["ручка r01 sn"] = new("7319", false), ["доставка"] = new(null, true) },
            new Dictionary<string, string>());

        var series = data.Products["7319"];
        Assert.Equal(("Ручка R01", "Ручки"), (series.Name, series.Group));
        Assert.Equal((4m, 30m, 3m), (series.Sold[0], series.Dollars[0], series.DollarQuantity[0]));
        Assert.Equal(55m, data.AllDollars[0]);
        Assert.Equal("Невідома", Assert.Single(data.Unresolved).Name);
        Assert.Equal(2, data.ResolvedNames);
    }
}
