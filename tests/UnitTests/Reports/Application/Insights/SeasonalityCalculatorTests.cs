using Reports.Application.Features.Insights.Queries.GetSalesSeasonality;
using Reports.Application.Features.Insights.Shared;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 R-20.</summary>
public sealed class SeasonalityCalculatorTests
{
    private static readonly Dictionary<string, string> Codes = new() { ["winter"] = "101" };

    private static ReportPeriod Whole(DateOnly month) =>
        ReportPeriod.Create(month, month.AddMonths(1).AddDays(-1)).Value;

    private static DateOnly Month(int year, int month) => new(year, month, 1);

    /// <summary>Whole months of 2025, January to <paramref name="last"/>.</summary>
    private static List<ReportPeriod> Year2025(int last = 12) =>
        Enumerable.Range(1, last).Select(month => Whole(Month(2025, month))).ToList();

    /// <summary>One sum a month of 2025: <paramref name="usual"/>, and the listed months their own value.</summary>
    private static IEnumerable<KeyMonthSum> Sales(string key, decimal usual, params (int Month, decimal Value)[] special) =>
        Enumerable.Range(1, 12).Select(month => new KeyMonthSum(Month(2025, month), key, key.ToUpperInvariant(),
            special.Where(item => item.Month == month).Select(item => item.Value).DefaultIfEmpty(usual).First()));

    private static SeasonalityDto Build(IReadOnlyList<ReportPeriod> stored, IEnumerable<KeyMonthSum> sums,
        bool onlySeasonal = true, string? search = null) =>
        SeasonalityCalculator.Build(stored, new GetSalesSeasonalityQuery(onlySeasonal, search), sums.ToList(), Codes);

    [Fact]
    public void Index_IsTheMonthOverTheYearsMean_AndThePeakWrapsDecemberToJanuary()
    {
        // 10 × 10 + 40 + 40 = 180 a year, mean 15.
        var seasonality = Build(Year2025(), Sales("winter", 10m, (12, 40m), (1, 40m)));

        Assert.True(seasonality.EnoughData);
        Assert.Equal(12, seasonality.WholeMonths);
        var row = Assert.Single(seasonality.Items);
        Assert.Equal(("winter", "WINTER", "101"), (row.Key, row.Name, row.Code));
        Assert.Equal(2.67m, row.Index[0]);
        Assert.Equal(0.67m, row.Index[5]);
        Assert.Equal(2.67m, row.Index[11]);
        Assert.Equal((12, 1, 11), (row.PeakFrom, row.PeakTo, row.BuyBefore));
        Assert.Equal(2.67m, row.PeakIndex);
        Assert.Equal(12, seasonality.Overall.Count);
        Assert.Equal(2.67m, seasonality.Overall[0]);
    }

    [Fact]
    public void MonthValue_IsAveragedOverTheYears_AndAMonthWithoutSaleCountsAsZero()
    {
        var stored = Year2025().Append(Whole(Month(2026, 1))).ToList();
        var sums = Sales("p", 10m, (3, 0m)).Where(sum => sum.Month.Month != 3)
            .Append(new KeyMonthSum(Month(2026, 1), "p", "P", 30m));

        var row = Assert.Single(Build(stored, sums, onlySeasonal: false).Items);

        // January (10 + 30) / 2 = 20, March 0, the rest 10: mean 120 / 12 = 10.
        Assert.Equal(2m, row.Index[0]);
        Assert.Equal(0m, row.Index[2]);
        Assert.Equal(1m, row.Index[1]);
    }

    [Fact]
    public void RunningMonth_IsLeftOut_AndFewerThan12WholeMonths_IsNotEnough()
    {
        var running = ReportPeriod.Create(Month(2025, 12), new DateOnly(2025, 12, 10)).Value;
        var stored = Year2025(11).Append(running).ToList();
        var notEnough = Build(stored, Sales("winter", 10m, (12, 400m)));
        Assert.False(notEnough.EnoughData);
        Assert.Equal(11, notEnough.WholeMonths);
        Assert.Empty(notEnough.Items);
        Assert.Empty(notEnough.Overall);
        Assert.Empty(notEnough.Soon);

        var withRunning = Year2025().Append(ReportPeriod.Create(Month(2026, 1), new DateOnly(2026, 1, 10)).Value).ToList();
        var flat = Build(withRunning, Sales("flat", 10m).Append(new KeyMonthSum(Month(2026, 1), "flat", "FLAT", 900m)),
            onlySeasonal: false);
        Assert.Equal(12, flat.WholeMonths);
        Assert.All(Assert.Single(flat.Items).Index, index => Assert.Equal(1m, index));
    }

    [Fact]
    public void Seasonal_NeedsFourMonthsSoldAndAPeakOfAtLeast130Percent()
    {
        var sums = Sales("flat", 10m, (7, 12m))
            .Concat(Sales("rare", 0m, (1, 50m), (2, 50m), (3, 50m)))
            .Concat(Sales("summer", 10m, (7, 30m), (8, 30m)));

        var seasonal = Build(Year2025(), sums);
        Assert.Equal(["summer"], seasonal.Items.Select(row => row.Key));
        Assert.Equal((7, 8, 6), (seasonal.Items[0].PeakFrom, seasonal.Items[0].PeakTo, seasonal.Items[0].BuyBefore));

        var all = Build(Year2025(), sums, onlySeasonal: false);
        Assert.Equal(3, all.Total);
        Assert.Equal("rare", all.Items[0].Key);
        Assert.Single(Build(Year2025(), sums, onlySeasonal: false, search: "Fla").Items);
    }

    [Fact]
    public void Soon_IsTheSeasonalProductsWhosePeakStartsInTheTwoMonthsAfterTheNewest()
    {
        // The newest stored month is December 2025: January and February come next.
        var sums = Sales("winter", 10m, (12, 40m), (1, 40m))
            .Concat(Sales("january", 10m, (1, 30m), (2, 30m)))
            .Concat(Sales("february", 10m, (2, 50m), (3, 50m)))
            .Concat(Sales("spring", 10m, (3, 30m), (4, 30m)));

        var seasonality = Build(Year2025(), sums);

        Assert.Equal(["february", "january"], seasonality.Soon.Select(row => row.Key));
        Assert.Equal(2, seasonality.SoonTotal);
        Assert.Equal(4, seasonality.Total);
        Assert.Equal("february", seasonality.Items[0].Key);
    }
}
