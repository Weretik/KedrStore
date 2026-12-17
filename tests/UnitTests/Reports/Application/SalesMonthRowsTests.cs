using Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;
using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace UnitTests.Reports.Application;

/// <summary>Spec reports/001 R-17: the totals of every stored sales month for the upload page.</summary>
public sealed class SalesMonthRowsTests
{
    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December = new(2026, 12, 1);

    private static readonly CodeResolver Resolver = new(
        new Dictionary<string, ManualCode> { ["доставка"] = new(null, true), ["ручка sn"] = new("7320", false) },
        new Dictionary<string, string> { ["петля 100*75"] = "912" },
        new Dictionary<string, string> { ["ручка r01"] = "7319" });

    [Fact]
    public void Build_ListsNewestFirst_WithTheMonthTotals()
    {
        var rows = SalesMonthRows.Build(
            [Stored(November, 30), Stored(December, 16)],
            [
                new SalesMonthTotals(November, 3, 2, 12.5m, 400m),
                new SalesMonthTotals(December, 1, 1, 2m, 0m),
            ],
            [], Resolver);

        Assert.Equal([December, November], rows.Select(row => row.Month));
        var november = rows[1];
        Assert.Equal((3, 2, 12.5m, 400m), (november.Lines, november.Buyers, november.Quantity, november.Dollars));
        Assert.True(november.IsWholeMonth);
        Assert.False(rows[0].IsWholeMonth);
    }

    [Fact]
    public void Build_CountsTheNamesTheCodeResolverCannotResolve_PerMonth()
    {
        var rows = SalesMonthRows.Build(
            [Stored(November, 30), Stored(December, 31)],
            [new SalesMonthTotals(November, 5, 1, 5m, 50m), new SalesMonthTotals(December, 2, 1, 2m, 20m)],
            [
                new SalesMonthName(November, "ручка r01 (шт.)"),
                new SalesMonthName(November, "ручка sn"),
                new SalesMonthName(November, "петля 100*75"),
                new SalesMonthName(November, "доставка"),
                new SalesMonthName(November, "невідома"),
                new SalesMonthName(November, "інша невідома"),
                new SalesMonthName(December, "ручка r01"),
            ],
            Resolver);

        Assert.Equal(0, rows[0].NamesWithoutCode);
        Assert.Equal(2, rows[1].NamesWithoutCode);
    }

    [Fact]
    public void Build_AMonthWithoutLines_HasZeroTotals()
    {
        var row = Assert.Single(SalesMonthRows.Build([Stored(November, 30)], [], [], Resolver));

        Assert.Equal((0, 0, 0m, 0m, 0), (row.Lines, row.Buyers, row.Quantity, row.Dollars, row.NamesWithoutCode));
    }

    private static StoredSalesMonth Stored(DateOnly month, int lastDay) =>
        new(month, month, new DateOnly(month.Year, month.Month, lastDay), "sale.xlsx",
            new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));
}
