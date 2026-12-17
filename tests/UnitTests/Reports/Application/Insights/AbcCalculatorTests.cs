using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Queries.GetSalesAbc;
using Reports.Application.Features.Insights.Shared;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 R-19, I-1, I-2.</summary>
public sealed class AbcCalculatorTests
{
    private static readonly DateOnly Oct = new(2026, 10, 1), Nov = new(2026, 11, 1), LastOct = new(2025, 10, 1),
        LastNov = new(2025, 11, 1);

    private static readonly Dictionary<string, string> Codes = new() { ["a"] = "101" };

    private static ReportPeriod Whole(DateOnly month) =>
        ReportPeriod.Create(month, month.AddMonths(1).AddDays(-1)).Value;

    private static SalesPeriod Period(params ReportPeriod[] stored) => SalesPeriod.Create(Oct, Nov, stored)!;

    private static AbcDto Build(SalesPeriod period, IReadOnlyList<KeyMonthSum> sums,
        DeviationSubject subject = DeviationSubject.Products, AbcClass? @class = null, string? search = null,
        int page = 1, int pageSize = 50) =>
        AbcCalculator.Build(period, new GetSalesAbcQuery(period.From, period.To, subject, @class, search, page, pageSize),
            sums, Codes);

    [Fact]
    public void Period_IsTheSharedSalesPeriod_AndNullWhenNoneIsStored()
    {
        Assert.Null(SalesPeriod.Create(Oct, Nov, [Whole(LastNov)]));

        var abc = Build(Period(Whole(Nov), Whole(LastOct)), [new(Nov, "a", "A", 10m)]);
        Assert.Equal((Oct, Nov, true), (abc.From, abc.To, abc.HasLastYear));
        Assert.False(Build(Period(Whole(Nov)), [new(Nov, "a", "A", 10m)]).HasLastYear);
    }

    [Fact]
    public void Classes_AreA_Below80Percent_B_Below95_AndC_TheRest()
    {
        KeyMonthSum[] sums =
        [
            new(Oct, "a", "A", 30m), new(Nov, "a", "A", 20m), new(Nov, "b", "B", 30m), new(Nov, "c", "C", 10m),
            new(Nov, "d", "D", 6m), new(Nov, "e", "E", 4m), new(Nov, "zero", "Нуль", 0m),
        ];

        var abc = Build(Period(Whole(Oct), Whole(Nov)), sums);

        Assert.Equal(["A", "A", "B", "B", "C"], abc.Items.Select(row => row.Class));
        Assert.Equal([1, 2, 3, 4, 5], abc.Items.Select(row => row.Rank));
        Assert.Equal(100m, abc.Turnover);
        Assert.Equal(5, abc.Total);
        var first = abc.Items[0];
        Assert.Equal(("a", "A", "101", 50m, 50m, 50m), (first.Key, first.Name, first.Code, first.Turnover, first.Share,
            first.CumulativeShare));
        Assert.Equal(96m, abc.Items[3].CumulativeShare);
        Assert.Equal([("A", 2, 80m, 80m), ("B", 2, 16m, 16m), ("C", 1, 4m, 4m)],
            abc.Classes.Select(item => (item.Class, item.Count, item.Turnover, item.Share)));
        Assert.Null(abc.Concentration);
    }

    [Fact]
    public void ClassFilter_SearchAndPaging_ChooseTheRows_TheSummaryStaysWhole()
    {
        KeyMonthSum[] sums =
        [
            new(Nov, "a", "Замок KOS 50", 50m), new(Nov, "b", "Циліндр ZINK", 30m), new(Nov, "c", "Ручка", 10m),
            new(Nov, "d", "Замок висячий", 6m), new(Nov, "e", "Петля", 4m),
        ];
        var period = Period(Whole(Nov));

        var b = Build(period, sums, @class: AbcClass.B);
        Assert.Equal(["Ручка", "Замок висячий"], b.Items.Select(row => row.Name));
        Assert.Equal(2, b.Total);
        Assert.Equal(3, b.Classes.Count);

        var search = Build(period, sums, search: "замок");
        Assert.Equal(["Замок KOS 50", "Замок висячий"], search.Items.Select(row => row.Name));
        Assert.Equal([1, 4], search.Items.Select(row => row.Rank));
        Assert.Single(Build(period, sums, search: "101").Items);

        var second = Build(period, sums, page: 2, pageSize: 2);
        Assert.Equal([3, 4], second.Items.Select(row => row.Rank));
        Assert.Equal(5, second.Total);
    }

    [Fact]
    public void Pareto_SamplesAtMost200RanksEvenly_KeepingTheFirstAndTheLast()
    {
        var many = AbcCalculator.SampleRanks(1000, AbcCalculator.ParetoPoints);
        Assert.Equal(200, many.Count);
        Assert.Equal(1, many[0]);
        Assert.Equal(1000, many[^1]);
        Assert.True(many.Zip(many.Skip(1)).All(pair => pair.First < pair.Second));
        Assert.Equal([1, 2, 3], AbcCalculator.SampleRanks(3, AbcCalculator.ParetoPoints));
        Assert.Empty(AbcCalculator.SampleRanks(0, AbcCalculator.ParetoPoints));

        var abc = Build(Period(Whole(Nov)), [new(Nov, "a", "A", 75m), new(Nov, "b", "B", 25m)]);
        Assert.Equal([(1, 75m), (2, 100m)], abc.Pareto.Select(point => (point.Rank, point.CumulativeShare)));
    }

    [Fact]
    public void LastYearClass_IsTheClassOverTheSameMonthsAYearEarlier()
    {
        KeyMonthSum[] sums =
        [
            new(Nov, "a", "A", 50m), new(Nov, "b", "B", 50m), new(Nov, "new", "Новий", 1m),
            new(LastNov, "a", "A", 4m), new(LastNov, "b", "B", 96m),
        ];

        var abc = Build(Period(Whole(Nov), Whole(LastNov)), sums);

        Assert.True(abc.HasLastYear);
        Assert.Equal(100m, abc.LastYearTurnover);
        var byKey = abc.Items.ToDictionary(row => row.Key);
        Assert.Equal("C", byKey["a"].LastYearClass);
        Assert.Equal("A", byKey["b"].LastYearClass);
        Assert.Null(byKey["new"].LastYearClass);

        var noBase = Build(Period(Whole(Nov)), sums);
        Assert.False(noBase.HasLastYear);
        Assert.Null(noBase.LastYearTurnover);
        Assert.All(noBase.Items, row => Assert.Null(row.LastYearClass));
    }

    [Fact]
    public void RunningMonth_ScalesItsMonthOfLastYear_ToTheSameShareOfDays()
    {
        var running = ReportPeriod.Create(Nov, new DateOnly(2026, 11, 15)).Value;
        var period = SalesPeriod.Create(Nov, Nov, [running, Whole(LastNov)])!;

        var abc = Build(period, [new(Nov, "a", "A", 10m), new(LastNov, "a", "A", 300m)]);
        Assert.Equal(150m, abc.LastYearTurnover);
    }

    [Fact]
    public void Buyers_HaveConcentration_TopTenNextFortyAndTheRest()
    {
        // 60 buyers: ten of 10, forty of 1, ten of 0.5: 100 + 40 + 5 = 145.
        var sums = Enumerable.Range(1, 60)
            .Select(index => new KeyMonthSum(Nov, $"b{index:00}", $"Покупець {index:00}",
                index <= 10 ? 10m : index <= 50 ? 1m : 0.5m))
            .Append(new KeyMonthSum(LastNov, "b01", "Покупець 01", 100m))
            .Append(new KeyMonthSum(LastNov, "b99", "Покупець 99", 100m))
            .ToList();

        var abc = Build(Period(Whole(Nov), Whole(LastNov)), sums, DeviationSubject.Buyers);

        var concentration = abc.Concentration!;
        Assert.Equal(69.0m, concentration.Top10Share);
        Assert.Equal(27.6m, concentration.Next40Share);
        Assert.Equal(3.4m, concentration.RestShare);
        Assert.Equal(10, concentration.RestCount);
        Assert.Equal(100m, concentration.LastYearTop10Share);
        Assert.Equal(5, concentration.TopBuyers.Count);
        Assert.Equal(("b01", 10m, 6.9m), (concentration.TopBuyers[0].Key, concentration.TopBuyers[0].Turnover,
            concentration.TopBuyers[0].Share));

        Assert.Null(Build(Period(Whole(Nov)), sums, DeviationSubject.Buyers).Concentration!.LastYearTop10Share);
    }
}
