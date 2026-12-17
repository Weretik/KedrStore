using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Overview.Queries.GetSalesOverview;

/// <summary>One month's dollar totals: turnover, buyers and products with any line, buyers with a dollar line.</summary>
public sealed record MonthTotals(DateOnly Month, decimal Turnover, int Buyers, int Products, int DollarBuyers);

/// <summary>One product or buyer in one month: its dollars (zero when it bought only in hryvnias).</summary>
public sealed record KeySum(DateOnly Month, string Key, string Name, decimal Turnover);

/// <summary>R-14: builds the «Огляд» from the sums one query each gave; pure, so the rules are tested apart.</summary>
public static class OverviewCalculator
{
    public const int DriversLimit = 5;
    public const int BuyersLimit = 20;

    public static SalesOverviewDto Build(MonthsToCompare months, ComparisonBase comparison,
        IReadOnlyList<MonthTotals> totals, IReadOnlyList<KeySum> products, IReadOnlyList<KeySum> buyers,
        IReadOnlyDictionary<string, string> productCodes, IReadOnlyDictionary<string, string> buyerCodes)
    {
        var target = months.Target;
        var share = DeviationRules.Share(target);
        var byMonth = totals.ToDictionary(total => total.Month);
        MonthTotals Of(ReportPeriod period) =>
            byMonth.GetValueOrDefault(period.Month) ?? new MonthTotals(period.Month, 0m, 0, 0, 0);
        var current = Of(target);
        var usual = months.Usual.Select(Of).ToList();
        MonthTotals? lastYear = months.LastYear is { } last ? Of(last) : null;

        decimal Whole(MonthTotals total) =>
            DeviationRules.ToWholeMonth(total.Turnover, months.All.First(period => period.Month == total.Month));
        var usualWhole = Math.Round(MonthStatistics.Median(usual.Select(Whole)), 2);
        var meanWhole = Math.Round(MonthStatistics.Mean(usual.Select(Whole)), 2);

        var useLastYear = comparison == ComparisonBase.LastYear && months.LastYear is not null;
        IReadOnlyList<ReportPeriod> baseMonths = useLastYear ? [months.LastYear!.Value] : months.Usual;

        return new SalesOverviewDto(
            target.Month, target.From, target.To, target.IsWholeMonth,
            months.Usual.Select(period => period.Month).ToList(),
            months.LastYear?.Month,
            useLastYear ? "lastYear" : "usual",
            new OverviewFigureDto(current.Turnover, Math.Round(usualWhole * share, 2),
                lastYear is null ? null : Math.Round(Whole(lastYear) * share, 2), Math.Round(meanWhole * share, 2)),
            Figure(current.Buyers, usual.Select(total => (decimal)total.Buyers), lastYear?.Buyers),
            Figure(current.Products, usual.Select(total => (decimal)total.Products), lastYear?.Products),
            Figure(Check(current), usual.Select(Check), lastYear is null ? null : Check(lastYear)),
            usualWhole,
            months.All.Select(period => Of(period))
                .Select(total => new OverviewMonthDto(total.Month, total.Turnover, Math.Round(Whole(total), 2),
                    months.All.First(period => period.Month == total.Month).IsWholeMonth))
                .ToList(),
            Drivers(products, target, baseMonths, share, productCodes),
            Drivers(buyers, target, baseMonths, share, buyerCodes),
            Lost(buyers, target, months.Usual, buyerCodes, out var lostTotal), lostTotal,
            New(buyers, target, months, buyerCodes, out var newTotal), newTotal,
            meanWhole);
    }

    private static decimal Check(MonthTotals total) =>
        total.DollarBuyers == 0 ? 0m : Math.Round(total.Turnover / total.DollarBuyers, 2);

    private static OverviewFigureDto Figure(decimal current, IEnumerable<decimal> usual, decimal? lastYear)
    {
        var values = usual.ToList();
        return new OverviewFigureDto(current, Math.Round(MonthStatistics.Median(values), 2), lastYear,
            Math.Round(MonthStatistics.Mean(values), 2));
    }

    /// <summary>
    /// Each key's base is the average of the base months (kept as the average: the drivers add up to the total), each scaled to a whole month, then to this period; the
    /// largest differences up and down, at most <see cref="DriversLimit"/> each.
    /// </summary>
    private static OverviewDriversDto Drivers(IReadOnlyList<KeySum> sums, ReportPeriod target,
        IReadOnlyList<ReportPeriod> baseMonths, decimal share, IReadOnlyDictionary<string, string> codes)
    {
        var drivers = sums.GroupBy(sum => sum.Key)
            .Select(group =>
            {
                var baseValue = baseMonths.Count == 0
                    ? 0m
                    : Math.Round(baseMonths.Average(period => DeviationRules.ToWholeMonth(
                        group.Where(sum => sum.Month == period.Month).Sum(sum => sum.Turnover), period)) * share, 2);
                var now = group.Where(sum => sum.Month == target.Month).Sum(sum => sum.Turnover);
                return new DriverDto(group.Key, group.OrderByDescending(sum => sum.Month).First().Name,
                    codes.GetValueOrDefault(group.Key), baseValue, now, now - baseValue);
            })
            .ToList();
        return new OverviewDriversDto(drivers.Sum(driver => driver.Base), drivers.Sum(driver => driver.Current),
            drivers.Where(driver => driver.Difference > 0m).OrderByDescending(driver => driver.Difference)
                .ThenBy(driver => driver.Name).Take(DriversLimit).ToList(),
            drivers.Where(driver => driver.Difference < 0m).OrderBy(driver => driver.Difference)
                .ThenBy(driver => driver.Name).Take(DriversLimit).ToList());
    }

    /// <summary>Regular buyers of the compared months (R-6 rule) with nothing at all this month, the biggest first.</summary>
    private static IReadOnlyList<LostBuyerDto> Lost(IReadOnlyList<KeySum> buyers, ReportPeriod target,
        IReadOnlyList<ReportPeriod> usual, IReadOnlyDictionary<string, string> codes, out int total)
    {
        var lost = buyers.GroupBy(sum => sum.Key)
            .Where(group => group.All(sum => sum.Month != target.Month))
            .Select(group =>
            {
                var bought = usual.Where(period => group.Any(sum => sum.Month == period.Month))
                    .Select(period => period.Month).ToList();
                var average = Math.Round(MonthStatistics.Median(usual.Select(period => DeviationRules.ToWholeMonth(
                    group.Where(sum => sum.Month == period.Month).Sum(sum => sum.Turnover), period))), 2);
                return new LostBuyerDto(group.Key, group.OrderByDescending(sum => sum.Month).First().Name,
                    codes.GetValueOrDefault(group.Key), average, bought);
            })
            .Where(buyer => DeviationRules.IsRegular(usual.Count, buyer.MonthsBought.Count))
            .OrderByDescending(buyer => buyer.Usual).ThenBy(buyer => buyer.Name)
            .ToList();
        total = lost.Count;
        return lost.Take(BuyersLimit).ToList();
    }

    /// <summary>Buyers of this month with nothing in any compared month nor the same month last year.</summary>
    private static IReadOnlyList<NewBuyerDto> New(IReadOnlyList<KeySum> buyers, ReportPeriod target,
        MonthsToCompare months, IReadOnlyDictionary<string, string> codes, out int total)
    {
        var earlier = months.Usual.Select(period => period.Month).ToHashSet();
        if (months.LastYear is { } last)
            earlier.Add(last.Month);
        var fresh = buyers.GroupBy(sum => sum.Key)
            .Where(group => group.Any(sum => sum.Month == target.Month) && group.All(sum => !earlier.Contains(sum.Month)))
            .Select(group => new NewBuyerDto(group.Key, group.First(sum => sum.Month == target.Month).Name,
                codes.GetValueOrDefault(group.Key), group.Where(sum => sum.Month == target.Month).Sum(sum => sum.Turnover)))
            .OrderByDescending(buyer => buyer.Turnover).ThenBy(buyer => buyer.Name)
            .ToList();
        total = fresh.Count;
        return fresh.Take(BuyersLimit).ToList();
    }
}
