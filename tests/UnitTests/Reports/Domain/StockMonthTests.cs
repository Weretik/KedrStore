using Reports.Domain.SalesMonths;
using Reports.Domain.StockMonths;
using Reports.Domain.StockMonths.Rows;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/003 S-1 (codes, merge), S-4 (replace) and the running month.</summary>
public sealed class StockMonthTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("7319", "7319")]
    [InlineData(" 007319 ", "7319")]
    [InlineData("7319.0", "7319")]
    public void Code_KeepsDigitsWithoutLeadingZeros(string text, string expected) =>
        Assert.Equal(expected, StockCode.Create(text).Value.Value);

    [Theory]
    [InlineData("")]
    [InlineData("73A9")]
    [InlineData("-5")]
    [InlineData("123456789012345678901")]
    public void Code_RefusesAnythingButDigits(string text) => Assert.True(StockCode.Create(text).IsFailure);

    [Fact]
    public void PartialPeriod_IsARunningMonth_AndTheSameCodeIsSummed()
    {
        var month = StockMonth.Create(Period(1, 17), "Рух.xlsx",
            [Row("7319", 10, 5, 3, 12, "KEDR"), Row("7319", 1, 1, 1, 1, "Інша"), Row("8311", 0, 0, 0, 0)], 2, Now).Value;

        Assert.True(month.IsPartial);
        Assert.Equal(new DateOnly(2026, 12, 1), month.Month);
        Assert.Equal(2, month.SkippedRows);
        Assert.Equal(2, month.Rows.Count);
        var row = month.Rows.Single(item => item.Code == "7319");
        Assert.Equal((11m, 6m, 4m, 13m), (row.Start, row.In, row.Out, row.End));
        Assert.Equal("KEDR", row.Group);
        Assert.Equal(month.Month, row.Month);
    }

    [Fact]
    public void WholePeriod_IsNotPartial() =>
        Assert.False(StockMonth.Create(Period(1, 31), "f", [Row("1", 0, 0, 0, 0)], 0, Now).Value.IsPartial);

    [Fact]
    public void NoRows_IsRefused() =>
        Assert.Equal("Reports.Stock.RowsRequired", StockMonth.Create(Period(1, 31), "f", [], 0, Now).Error!.Code);

    [Fact]
    public void Replace_ChangesEveryRow_OnlyForTheSameMonth()
    {
        var month = StockMonth.Create(Period(1, 17), "a", [Row("1", 1, 1, 1, 1)], 0, Now).Value;

        var replaced = month.Replace(Period(1, 31), "b", [Row("2", 0, 5, 1, 4)], 0, Now.AddDays(20));
        var other = month.Replace(ReportPeriod.Create(new(2026, 11, 1), new(2026, 11, 30)).Value, "c",
            [Row("3", 0, 0, 0, 0)], 0, Now);

        Assert.True(replaced.IsSuccess);
        Assert.False(month.IsPartial);
        Assert.Equal("2", Assert.Single(month.Rows).Code);
        Assert.Equal("b", month.SourceName);
        Assert.True(other.IsFailure);
        Assert.Equal("2", Assert.Single(month.Rows).Code);
    }

    [Fact]
    public void NegativeQuantity_IsKeptAndMarked()
    {
        var data = Row("5", 0, -2, -2, 0);
        Assert.True(data.IsNegative);
        Assert.Equal(-2m, StockMonth.Create(Period(1, 31), "f", [data], 0, Now).Value.Rows.Single().In);
    }

    private static ReportPeriod Period(int from, int to) =>
        ReportPeriod.Create(new DateOnly(2026, 12, from), new DateOnly(2026, 12, to)).Value;

    private static StockRowData Row(string code, decimal start, decimal @in, decimal @out, decimal end,
        string? group = null) =>
        new(StockCode.Create(code).Value, $"Товар {code} (шт.)", group, start, @in, @out, end);
}
