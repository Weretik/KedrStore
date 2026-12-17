using Reports.Application.Features.Comparison;
using Reports.Application.Features.Overview.Queries.GetSalesOverview;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application;

/// <summary>Spec reports/001 R-14.</summary>
public sealed class OverviewCalculatorTests
{
    private static readonly DateOnly Aug = new(2026, 8, 1), Sep = new(2026, 9, 1), Oct = new(2026, 10, 1),
        Nov = new(2026, 11, 1), LastNov = new(2025, 11, 1);

    private static ReportPeriod Whole(DateOnly month) =>
        ReportPeriod.Create(month, month.AddMonths(1).AddDays(-1)).Value;

    private static readonly NoCodes Codes = new();

    private static MonthsToCompare Months(bool withLastYear = true)
    {
        var usual = new[] { Whole(Aug), Whole(Sep), Whole(Oct) };
        var all = usual.Append(Whole(Nov)).ToList();
        if (withLastYear)
            all.Insert(0, Whole(LastNov));
        return new MonthsToCompare(Whole(Nov), usual, withLastYear ? Whole(LastNov) : null, all);
    }

    [Fact]
    public void Figures_CompareWithUsualAndLastYear()
    {
        var overview = OverviewCalculator.Build(Months(), ComparisonBase.Usual,
            [
                new MonthTotals(LastNov, 80m, 4, 10, 4), new MonthTotals(Aug, 90m, 3, 9, 3),
                new MonthTotals(Sep, 100m, 3, 9, 3), new MonthTotals(Oct, 110m, 3, 9, 3),
                new MonthTotals(Nov, 120m, 2, 8, 2),
            ], [], [], Codes, Codes);

        Assert.Equal(new OverviewFigureDto(120m, 100m, 80m, 100m), overview.Turnover);
        Assert.Equal(new OverviewFigureDto(2m, 3m, 4m, 3m), overview.Buyers);
        Assert.Equal(60m, overview.AverageCheck.Current);
        Assert.Equal(100m, overview.UsualMonthTurnover);
        Assert.Equal(5, overview.Months.Count);
        Assert.Equal(LastNov, overview.LastYearMonth);
    }

    [Fact]
    public void Usual_IsTheMedian_AndTheMeanStandsNextToIt()
    {
        var overview = OverviewCalculator.Build(Months(false), ComparisonBase.Usual,
            [
                new MonthTotals(Aug, 90m, 3, 9, 3), new MonthTotals(Sep, 100m, 3, 9, 3),
                new MonthTotals(Oct, 200m, 3, 9, 3), new MonthTotals(Nov, 120m, 2, 8, 2),
            ], [], [], Codes, Codes);

        Assert.Equal(100m, overview.Turnover.Usual);
        Assert.Equal(130m, overview.Turnover.Mean);
        Assert.Equal(100m, overview.UsualMonthTurnover);
        Assert.Equal(130m, overview.MeanMonthTurnover);
    }

    [Fact]
    public void Drivers_AreTheBiggestDifferencesAgainstTheBase()
    {
        KeySum[] products =
        [
            new(Aug, "a", "A", 10m), new(Sep, "a", "A", 10m), new(Oct, "a", "A", 10m), new(Nov, "a", "A", 40m),
            new(Aug, "b", "B", 30m), new(Sep, "b", "B", 30m), new(Oct, "b", "B", 30m), new(Nov, "b", "B", 6m),
            new(LastNov, "b", "B", 6m),
        ];

        var usual = OverviewCalculator.Build(Months(), ComparisonBase.Usual, [], products, [], Codes, Codes);
        Assert.Equal("A", Assert.Single(usual.ProductDrivers.Growth).Name);
        Assert.Equal(30m, usual.ProductDrivers.Growth[0].Difference);
        Assert.Equal(-24m, Assert.Single(usual.ProductDrivers.Decline).Difference);
        Assert.Equal(40m, usual.ProductDrivers.Base);

        var lastYear = OverviewCalculator.Build(Months(), ComparisonBase.LastYear, [], products, [], Codes, Codes);
        Assert.Equal("lastYear", lastYear.Base);
        Assert.Empty(lastYear.ProductDrivers.Decline);
        Assert.Equal(["A"], lastYear.ProductDrivers.Growth.Select(driver => driver.Name));

        var noLastYear = OverviewCalculator.Build(Months(false), ComparisonBase.LastYear, [], products, [], Codes, Codes);
        Assert.Equal("usual", noLastYear.Base);
    }

    [Fact]
    public void RegularBuyersWithNothingThisMonth_AreLost_AndFirstTimeBuyers_AreNew()
    {
        KeySum[] buyers =
        [
            new(Aug, "orion", "ОРІОН", 100m), new(Sep, "orion", "ОРІОН", 200m), new(Oct, "orion", "ОРІОН", 0m),
            new(Aug, "once", "Разовий", 50m),
            new(Aug, "stay", "Постійний", 10m), new(Sep, "stay", "Постійний", 10m), new(Nov, "stay", "Постійний", 10m),
            new(Nov, "fresh", "Новий", 70m),
            new(LastNov, "back", "Повернувся", 5m), new(Nov, "back", "Повернувся", 5m),
        ];

        var overview = OverviewCalculator.Build(Months(), ComparisonBase.Usual, [], [], buyers, Codes, Codes);

        var lost = Assert.Single(overview.LostBuyers);
        Assert.Equal("ОРІОН", lost.Name);
        Assert.Equal(100m, lost.Usual);
        Assert.Equal([Aug, Sep, Oct], lost.MonthsBought);
        Assert.Equal(1, overview.LostBuyersTotal);
        Assert.Equal("Новий", Assert.Single(overview.NewBuyers).Name);
    }

    private sealed class NoCodes : Dictionary<string, string>;
}
