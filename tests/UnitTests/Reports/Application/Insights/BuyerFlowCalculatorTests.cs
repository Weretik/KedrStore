using Reports.Application.Features.Insights.Queries.GetBuyerFlow;
using Reports.Application.Features.Insights.Shared;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 R-18.</summary>
public sealed class BuyerFlowCalculatorTests
{
    private static DateOnly M(int year, int month) => new(year, month, 1);

    private static ReportPeriod Whole(DateOnly month) =>
        ReportPeriod.Create(month, month.AddMonths(1).AddDays(-1)).Value;

    /// <summary>January 2025 to June 2026 are stored.</summary>
    private static SalesPeriod Period(DateOnly from, DateOnly to) =>
        SalesPeriod.Create(from, to, Enumerable.Range(0, 18).Select(index => Whole(M(2025, 1).AddMonths(index))).ToList())!;

    private static GetBuyerFlowQuery Query(BuyerFlowGroup group, DateOnly? from = null, DateOnly? to = null,
        int lostAfter = 3, string? search = null) =>
        new(from ?? M(2026, 4), to ?? M(2026, 6), lostAfter, group, search);

    private static readonly Dictionary<string, string> Codes = new() { ["gone"] = "000007" };

    private static readonly KeyMonthSum[] Buyers =
    [
        new(M(2026, 5), "new", "Нова Брама", 100m), new(M(2026, 6), "new", "Нова Брама", 50m),
        new(M(2025, 10), "back", "Повернувся", 20m), new(M(2026, 4), "back", "Повернувся", 80m),
        new(M(2026, 2), "short", "Коротка пауза", 10m), new(M(2026, 4), "short", "Коротка пауза", 40m),
        new(M(2025, 1), "gone", "Арка Дім", 999m), new(M(2025, 3), "gone", "Арка Дім", 30m),
        new(M(2025, 12), "gone", "Арка Дім", 30m), new(M(2026, 1), "gone", "Арка Дім", 30m),
        new(M(2026, 3), "late", "Постійний", 10m), new(M(2026, 5), "late", "Постійний", 60m),
    ];

    private static readonly BuyerProductSum[] Products =
    [
        new("gone", "x", "Замок", M(2025, 1), 999m), new("gone", "x", "Замок", M(2025, 3), 30m),
        new("gone", "y", "Циліндр", M(2025, 12), 30m), new("gone", "y", "Циліндр", M(2026, 1), 30m),
        new("late", "x", "Замок", M(2026, 5), 60m),
    ];

    [Fact]
    public void Buyers_AreNewReturnedLostOrRegular_WithTheirDollars()
    {
        var dto = BuyerFlowCalculator.Build(Period(M(2026, 4), M(2026, 6)), Query(BuyerFlowGroup.New), Buyers, Products, Codes);

        Assert.Equal(330m, dto.PeriodTurnover);
        Assert.Equal(new BuyerFlowGroupDto(1, 150m, null), dto.Summary.New);
        Assert.Equal(new BuyerFlowGroupDto(1, 80m, null), dto.Summary.Returned);
        // Lost: what it bought in the 12 months up to its last purchase (January 2025 is older).
        Assert.Equal(new BuyerFlowGroupDto(1, 90m, null), dto.Summary.Lost);
        Assert.Equal(new BuyerFlowGroupDto(2, 100m, 30.3m), dto.Summary.Regular);
        Assert.Equal(["Нова Брама"], dto.Rows.Select(row => row.Name));
    }

    [Fact]
    public void Returned_NeedsAGapOfLostAfterMonths()
    {
        var period = Period(M(2026, 4), M(2026, 6));

        Assert.Equal(["back"], BuyerFlowCalculator.Build(period, Query(BuyerFlowGroup.Returned), Buyers, Products, Codes)
            .Rows.Select(row => row.Key));
        // A gap of five months is not enough when a buyer is lost only after six.
        var longer = BuyerFlowCalculator.Build(period, Query(BuyerFlowGroup.Returned, lostAfter: 6), Buyers, Products, Codes);
        Assert.Empty(longer.Rows);
        Assert.Equal(3, longer.Summary.Regular.Count);
    }

    [Fact]
    public void LostRow_CarriesTheYearUpToItsLastPurchase()
    {
        var dto = BuyerFlowCalculator.Build(Period(M(2026, 4), M(2026, 6)), Query(BuyerFlowGroup.Lost), Buyers, Products, Codes);

        var row = Assert.Single(dto.Rows);
        Assert.Equal(new BuyerFlowRowDto("gone", "Арка Дім", "000007", M(2025, 1), M(2026, 1), M(2026, 4), 90m, 3,
            "Циліндр"), row);
    }

    [Fact]
    public void Lost_IsCountedOnlyWhenTheStoredMonthsShowTheGap()
    {
        KeyMonthSum[] buyers = [new(M(2026, 4), "quiet", "Тихий", 10m), new(M(2026, 3), "gone", "Арка Дім", 10m)];

        // July is not stored yet: «quiet» would become lost in July, but nothing shows it.
        var dto = BuyerFlowCalculator.Build(Period(M(2026, 5), M(2026, 7)), Query(BuyerFlowGroup.Lost, M(2026, 5), M(2026, 7)),
            buyers, [], Codes);

        Assert.Equal(["gone"], dto.Rows.Select(row => row.Key));
        Assert.Equal([0, 1, 0], dto.Months.Select(month => month.Lost));
    }

    [Fact]
    public void Regular_IsOrderedByTurnover_AndCountsMonthsOfItsYear()
    {
        var dto = BuyerFlowCalculator.Build(Period(M(2026, 4), M(2026, 6)), Query(BuyerFlowGroup.Regular), Buyers, Products, Codes);

        Assert.Equal(["late", "short"], dto.Rows.Select(row => row.Key));
        Assert.Equal((M(2026, 5), 60m, 2, "Замок"), (dto.Rows[0].LastMonth, dto.Rows[0].Turnover, dto.Rows[0].MonthsBought,
            dto.Rows[0].TopProduct));
        Assert.Null(dto.Rows[0].LostMonth);
        Assert.Null(dto.Rows[1].TopProduct);
    }

    [Fact]
    public void Months_CountNewAndLostBuyers_AndAgreeWithTheSummary()
    {
        // Lost after two months: «flash» came in February and was lost in April of the same period; «short» came in
        // February too, and «back» and «short» are lost in June after their April purchases.
        KeyMonthSum[] buyers = [.. Buyers, new(M(2026, 2), "flash", "Разовий", 5m)];
        var dto = BuyerFlowCalculator.Build(Period(M(2026, 1), M(2026, 6)),
            Query(BuyerFlowGroup.Lost, M(2026, 1), M(2026, 6), lostAfter: 2), buyers, Products, Codes);

        Assert.Equal([M(2026, 1), M(2026, 2), M(2026, 3), M(2026, 4), M(2026, 5), M(2026, 6)],
            dto.Months.Select(month => month.Month));
        Assert.Equal([0, 2, 1, 0, 1, 0], dto.Months.Select(month => month.New));
        Assert.Equal([0, 0, 1, 1, 0, 2], dto.Months.Select(month => month.Lost));
        Assert.Equal(dto.Months.Sum(month => month.New), dto.Summary.New.Count);
        Assert.Equal(dto.Months.Sum(month => month.Lost), dto.Summary.Lost.Count);
        Assert.Equal(["back", "flash", "gone", "short"], dto.Rows.Select(row => row.Key).Order());
    }

    [Fact]
    public void PageWindows_AreTheYearUpToEachRowsLastPurchase_AndSearchNarrowsThem()
    {
        var period = Period(M(2026, 4), M(2026, 6));

        Assert.Equal([new BuyerWindow("late", M(2025, 6), M(2026, 5)), new BuyerWindow("short", M(2025, 5), M(2026, 4))],
            BuyerFlowCalculator.PageWindows(period, Query(BuyerFlowGroup.Regular), Buyers, Codes));
        Assert.Equal(["gone"], BuyerFlowCalculator.PageWindows(period,
            Query(BuyerFlowGroup.Lost, search: "000007"), Buyers, Codes).Select(window => window.Key));
        Assert.Empty(BuyerFlowCalculator.PageWindows(period, Query(BuyerFlowGroup.Lost, search: "брама"), Buyers, Codes));
    }
}
