using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Queries.GetYearOverYear;
using Reports.Application.Features.Insights.Shared;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 R-17.</summary>
public sealed class YearOverYearCalculatorTests
{
    private static readonly DateOnly Jan25 = new(2025, 1, 1), Feb25 = new(2025, 2, 1), Mar25 = new(2025, 3, 1),
        Jan26 = new(2026, 1, 1), Feb26 = new(2026, 2, 1), Mar26 = new(2026, 3, 1);

    private static readonly Dictionary<string, string> Codes = new() { ["a"] = "101" };

    private static ReportPeriod Whole(DateOnly month) =>
        ReportPeriod.Create(month, month.AddMonths(1).AddDays(-1)).Value;

    private static SalesPeriod Period(bool withLastYear = true, ReportPeriod? lastMonth = null)
    {
        var stored = new List<ReportPeriod> { Whole(Jan26), Whole(Feb26), lastMonth ?? Whole(Mar26) };
        if (withLastYear)
            stored.InsertRange(0, [Whole(Jan25), Whole(Feb25), Whole(Mar25)]);
        return SalesPeriod.Create(Jan26, Mar26, stored)!;
    }

    private static GetYearOverYearQuery Query(YearOverYearGroup group = YearOverYearGroup.All, string? search = null,
        int page = 1, int pageSize = 50) =>
        new(Jan26, Mar26, DeviationSubject.Products, group, search, page, pageSize);

    private static readonly KeyMonthSum[] Sums =
    [
        new(Jan25, "a", "Замок", 100m), new(Jan26, "a", "Замок", 150m),
        new(Feb25, "b", "Циліндр", 200m), new(Feb26, "b", "Циліндр", 50m),
        new(Mar26, "c", "Нова ручка", 30m),
        new(Mar25, "d", "Стара ручка", 40m),
        new(Jan25, "e", "Петля", 10m), new(Jan26, "e", "Петля", 10m),
    ];

    [Fact]
    public void Rows_FallIntoGrowthDeclineAndNew_WithTotals()
    {
        var dto = YearOverYearCalculator.Build(Period(), Query(), Sums, Codes);

        Assert.True(dto.Period.HasLastYear);
        Assert.Equal(new YearOverYearTurnoverDto(240m, 350m, -110m, -31.4m), dto.Turnover);
        Assert.Equal(new YearOverYearGroupDto(1, 50m), dto.Summary.Growth);
        Assert.Equal(new YearOverYearGroupDto(2, -190m), dto.Summary.Decline);
        Assert.Equal(new YearOverYearGroupDto(1, 30m), dto.Summary.New);
        Assert.Equal(["a"], dto.TopGrowth.Select(row => row.Key));
        Assert.Equal(["b", "d"], dto.TopDecline.Select(row => row.Key));
        // «all» is every row, the biggest change either way first.
        Assert.Equal(["b", "a", "d", "c", "e"], dto.Rows.Select(row => row.Key));
        Assert.Equal(5, dto.Total);

        var a = dto.Rows.Single(row => row.Key == "a");
        Assert.Equal(("Замок", "101", 100m, 150m, 50m, 50m), (a.Name, a.Code, a.Base, a.Current, a.Difference, a.Percent));
        Assert.Equal([new YearOverYearMonthDto(Jan26, 100m, 150m), new(Feb26, 0m, 0m), new(Mar26, 0m, 0m)], a.Months);
        Assert.Null(dto.Rows.Single(row => row.Key == "c").Percent);
    }

    [Theory]
    [InlineData(YearOverYearGroup.Growth, new[] { "a" })]
    [InlineData(YearOverYearGroup.Decline, new[] { "b", "d" })]
    [InlineData(YearOverYearGroup.New, new[] { "c" })]
    public void Page_ShowsTheChosenGroup(YearOverYearGroup group, string[] keys) =>
        Assert.Equal(keys, YearOverYearCalculator.Build(Period(), Query(group), Sums, Codes).Rows.Select(row => row.Key));

    [Fact]
    public void Search_AndPaging_NarrowThePageOnly()
    {
        var byCode = YearOverYearCalculator.Build(Period(), Query(search: "101"), Sums, Codes);
        Assert.Equal(["a"], byCode.Rows.Select(row => row.Key));
        Assert.Equal(1, byCode.Total);
        Assert.Equal(2, byCode.Summary.Decline.Count);

        var second = YearOverYearCalculator.Build(Period(), Query(search: "ручка", page: 2, pageSize: 1), Sums, Codes);
        Assert.Equal(["c"], second.Rows.Select(row => row.Key));
        Assert.Equal(2, second.Total);
    }

    [Fact]
    public void TopLists_HoldAtMostEight()
    {
        var sums = Enumerable.Range(1, 10)
            .SelectMany(index => new KeyMonthSum[]
            {
                new(Jan25, $"up{index}", $"Up {index}", 10m), new(Jan26, $"up{index}", $"Up {index}", 10m + index),
                new(Jan25, $"down{index}", $"Down {index}", 100m), new(Jan26, $"down{index}", $"Down {index}", 100m - index),
            })
            .ToList();

        var dto = YearOverYearCalculator.Build(Period(), Query(), sums, Codes);

        Assert.Equal(8, dto.TopGrowth.Count);
        Assert.Equal("up10", dto.TopGrowth[0].Key);
        Assert.Equal(8, dto.TopDecline.Count);
        Assert.Equal("down10", dto.TopDecline[0].Key);
        Assert.Equal(10, dto.Summary.Growth.Count);
    }

    [Fact]
    public void RunningMonth_IsComparedWithTheSamePartOfLastYearsMonth()
    {
        var running = ReportPeriod.Create(Mar26, new DateOnly(2026, 3, 15)).Value;
        KeyMonthSum[] sums = [new(Mar25, "a", "Замок", 310m), new(Mar26, "a", "Замок", 100m)];

        var dto = YearOverYearCalculator.Build(Period(lastMonth: running), Query(), sums, Codes);

        var row = Assert.Single(dto.Rows);
        Assert.Equal(150m, row.Base);
        Assert.Equal(-50m, row.Difference);
        Assert.Equal(150m, row.Months[2].Base);
        Assert.Equal(150m, dto.Turnover.Base);
    }

    [Fact]
    public void WithoutLastYear_OnlyTheCurrentTotalIsGiven()
    {
        KeyMonthSum[] sums = [new(Jan26, "a", "Замок", 150m), new(Feb26, "b", "Циліндр", 50m)];

        var dto = YearOverYearCalculator.Build(Period(withLastYear: false), Query(), sums, Codes);

        Assert.False(dto.Period.HasLastYear);
        Assert.Equal(new YearOverYearTurnoverDto(200m, null, null, null), dto.Turnover);
        Assert.Equal(new YearOverYearGroupDto(0, 0m), dto.Summary.New);
        Assert.Empty(dto.TopGrowth);
        Assert.Empty(dto.Rows);
        Assert.Equal(0, dto.Total);
    }
}
