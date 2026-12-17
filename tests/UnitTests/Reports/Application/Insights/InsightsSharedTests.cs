using Reports.Application.Features.Insights.Shared;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 I-1 (period), I-2 (last year, running month), I-3 (search), I-4 (paging), percents.</summary>
public sealed class InsightsSharedTests
{
    private static ReportPeriod Whole(int year, int month) =>
        ReportPeriod.Create(new DateOnly(year, month, 1), new DateOnly(year, month, 1).AddMonths(1).AddDays(-1)).Value;

    [Fact]
    public void Period_TakesWholeMonthsFromAnyDay_AndKnowsItsBase()
    {
        var period = SalesPeriod.Create(new DateOnly(2026, 1, 20), new DateOnly(2026, 3, 5),
            [Whole(2025, 2), Whole(2026, 1), Whole(2026, 2)])!;

        Assert.Equal(new DateOnly(2026, 1, 1), period.From);
        Assert.Equal(new DateOnly(2026, 3, 1), period.To);
        Assert.Equal([new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 1)], period.Months);
        Assert.Equal(new DateOnly(2025, 1, 1), period.BaseFrom);
        Assert.Equal(new DateOnly(2025, 3, 1), period.BaseTo);
        Assert.True(period.HasLastYear);
        Assert.True(period.IsStored(new DateOnly(2026, 2, 1)));
        Assert.False(period.IsStored(new DateOnly(2026, 3, 1)));
        Assert.Equal(new DateOnly(2026, 2, 1), period.NewestStored);
        Assert.Null(period.Running);
        Assert.Equal(3, SalesPeriod.MonthCount(new DateOnly(2026, 1, 31), new DateOnly(2026, 3, 1)));
        Assert.Equal(24, SalesPeriod.MonthCount(new DateOnly(2025, 1, 1), new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Period_WithNoStoredMonth_IsNull_AndWithoutBaseMonths_HasNoLastYear()
    {
        Assert.Null(SalesPeriod.Create(new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 1), [Whole(2026, 4)]));

        var period = SalesPeriod.Create(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 1), [Whole(2026, 4)])!;
        Assert.False(period.HasLastYear);
        Assert.False(period.ToDto().HasLastYear);
    }

    [Fact]
    public void RunningMonth_ScalesItsBaseMonthToTheSameShareOfDays()
    {
        var running = ReportPeriod.Create(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 15)).Value;
        var period = SalesPeriod.Create(new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 1),
            [Whole(2025, 2), Whole(2025, 3), Whole(2026, 2), running])!;

        Assert.Equal(running, period.Running);
        Assert.Equal(new DateOnly(2026, 3, 15), period.ToDto().RunningUntil);
        // 15 of 31 days of last March.
        Assert.Equal(150m, period.ScaleBase(new DateOnly(2025, 3, 1), 310m));
        Assert.Equal(310m, period.ScaleBase(new DateOnly(2025, 2, 1), 310m));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("  ", true)]
    [InlineData("замок kos", true)]
    [InlineData("ЗАМОК 101", true)]
    [InlineData("замок циліндр", false)]
    public void Search_NeedsEveryWordInTheNameOrTheCode(string? search, bool matches) =>
        Assert.Equal(matches, InsightNames.Matches(search, "CLASS Замок висячий KOS 50 (шт.)", "101"));

    [Fact]
    public void Paging_TakesThePageOfTheRows()
    {
        var rows = Enumerable.Range(1, 60).ToList();

        Assert.Equal(Enumerable.Range(26, 25), InsightPaging.Page(rows, 2, 25));
        Assert.Empty(InsightPaging.Page(rows, 3, 50));
    }

    [Fact]
    public void Percents_AreZeroTo100_WithOneDecimal()
    {
        Assert.Equal(33.3m, InsightPercent.Of(1m, 3m));
        Assert.Equal(0m, InsightPercent.Of(5m, 0m));
        Assert.Equal(-12.5m, InsightPercent.Change(-1m, 8m));
        Assert.Null(InsightPercent.Change(5m, 0m));
        Assert.Equal(69.0m, InsightPercent.Round(68.97m));
    }
}
