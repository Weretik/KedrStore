using BuildingBlocks.Domain.Monetary;
using Reports.Domain.Names;
using Reports.Domain.SalesMonths;
using Reports.Domain.SalesMonths.Lines;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-1, R-3, R-4.</summary>
public sealed class SalesMonthTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Period_IsOneMonth_AndKnowsWhetherItIsWhole()
    {
        var part = ReportPeriod.Create(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 16)).Value;
        Assert.Equal(new DateOnly(2026, 12, 1), part.Month);
        Assert.False(part.IsWholeMonth);
        Assert.Equal(16, part.Days);
        Assert.True(ReportPeriod.Create(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)).Value.IsWholeMonth);

        Assert.True(ReportPeriod.Create(new DateOnly(2026, 11, 20), new DateOnly(2026, 12, 5)).IsFailure);
        Assert.True(ReportPeriod.Create(new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 5)).IsFailure);
    }

    [Fact]
    public void SameProduct_OfSameBuyer_IsSummed()
    {
        var month = SalesMonth.Create(November, "nov.xlsx",
        [
            Line("ОРІОН ТОВ", "KEDR циліндр ZINK M60 ZN (30*30) (шт.)", 6, 19.46m),
            Line("орion тов", "x", 1, 1m),
            Line("ОРІОН  ТОВ", "KEDR  циліндр ZINK M60 ZN (30*30) (шт.)", 4, 12m),
        ], Now).Value;

        Assert.Equal(2, month.Lines.Count);
        var merged = month.Lines.Single(line => line.ProductKey.StartsWith("kedr"));
        Assert.Equal(10, merged.Quantity);
        Assert.Equal(31.46m, merged.Turnover);
        Assert.All(month.Lines, line => Assert.Equal(new DateOnly(2026, 11, 1), line.Month));
    }

    [Fact]
    public void NoLines_IsRefused() =>
        Assert.Equal("Reports.Lines.Required", SalesMonth.Create(November, "x.xlsx", [], Now).Error!.Code);

    [Fact]
    public void Replace_SwapsEveryLine_OfTheSameMonthOnly()
    {
        var month = SalesMonth.Create(November, "old.xlsx", [Line("A", "P1", 1, 1m), Line("A", "P2", 1, 1m)], Now)
            .Value;

        Assert.True(month.Replace(November, "new.xlsx", [Line("B", "P3", 5, 7m)], Now.AddHours(1)).IsSuccess);
        Assert.Equal("new.xlsx", month.SourceName);
        Assert.Equal("P3", Assert.Single(month.Lines).ProductName);
        Assert.NotNull(month.UpdatedAt);

        var december = ReportPeriod.Create(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 16)).Value;
        Assert.True(month.Replace(december, "dec.xlsx", [Line("B", "P3", 5, 7m)], Now).IsFailure);
        Assert.Equal("new.xlsx", month.SourceName);
    }

    private static ReportPeriod November => ReportPeriod.Create(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)).Value;

    private static SalesLineData Line(string buyer, string product, decimal quantity, decimal turnover) =>
        new(ReportName.Create(buyer).Value, ReportName.Create(product).Value, quantity, turnover, CurrencyCode.Usd);
}
