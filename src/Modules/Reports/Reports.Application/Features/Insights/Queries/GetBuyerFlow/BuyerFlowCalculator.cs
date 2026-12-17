using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerFlow;

/// <summary>One buyer's dollars for one product in one month (the page's buyers only).</summary>
public sealed record BuyerProductSum(string BuyerKey, string ProductKey, string ProductName, DateOnly Month,
    decimal Dollars);

/// <summary>The 12 months up to a listed buyer's last purchase, <paramref name="From"/> to <paramref name="To"/>.</summary>
public sealed record BuyerWindow(string Key, DateOnly From, DateOnly To);

/// <summary>
/// R-18: sorts every buyer into new, returned, lost and regular from its months with a dollar purchase; pure, so the
/// rules are tested apart. <see cref="PageWindows"/> tells the handler whose products to read for the page.
/// </summary>
public static class BuyerFlowCalculator
{
    public const int YearMonths = 12;

    /// <param name="buyers">One row per buyer and stored month with a dollar line, over every stored month.</param>
    public static IReadOnlyList<BuyerWindow> PageWindows(SalesPeriod period, GetBuyerFlowQuery query,
        IReadOnlyList<KeyMonthSum> buyers, IReadOnlyDictionary<string, string> codes) =>
        Listed(Classify(period, query.LostAfter, buyers), query, codes, out _)
            .Select(buyer => new BuyerWindow(buyer.Key, buyer.Last.AddMonths(1 - YearMonths), buyer.Last))
            .ToList();

    /// <param name="products">The page's buyers by product and month, at least over their <see cref="PageWindows"/>.</param>
    public static BuyerFlowDto Build(SalesPeriod period, GetBuyerFlowQuery query, IReadOnlyList<KeyMonthSum> buyers,
        IReadOnlyList<BuyerProductSum> products, IReadOnlyDictionary<string, string> codes)
    {
        var all = Classify(period, query.LostAfter, buyers);
        var periodTurnover = all.Sum(buyer => buyer.PeriodTurnover);
        var regular = all.Where(buyer => buyer.Is(BuyerFlowGroup.Regular)).ToList();
        var regularTurnover = regular.Sum(buyer => buyer.PeriodTurnover);
        var summary = new BuyerFlowSummaryDto(
            Summary(all, BuyerFlowGroup.New), Summary(all, BuyerFlowGroup.Returned), Summary(all, BuyerFlowGroup.Lost),
            new BuyerFlowGroupDto(regular.Count, regularTurnover,
                periodTurnover == 0m ? 0m : Math.Round(regularTurnover / periodTurnover * 100m, 1)));
        var months = period.Months
            .Select(month => new BuyerFlowMonthDto(month,
                all.Count(buyer => buyer.First == month),
                all.Count(buyer => buyer.LostMonth == month)))
            .ToList();

        var listed = Listed(all, query, codes, out var total);
        var lost = query.Group == BuyerFlowGroup.Lost;
        var rows = listed.Select(buyer =>
            {
                var from = buyer.Last.AddMonths(1 - YearMonths);
                var top = products.Where(sum => sum.BuyerKey == buyer.Key && sum.Month >= from && sum.Month <= buyer.Last)
                    .GroupBy(sum => sum.ProductKey)
                    .Select(product => (Name: product.OrderByDescending(sum => sum.Month).First().ProductName,
                        Dollars: product.Sum(sum => sum.Dollars)))
                    .OrderByDescending(product => product.Dollars).ThenBy(product => product.Name, StringComparer.Ordinal)
                    .FirstOrDefault();
                return new BuyerFlowRowDto(buyer.Key, buyer.Name, codes.GetValueOrDefault(buyer.Key), buyer.First,
                    buyer.Last, lost ? buyer.LostMonth : null, buyer.Turnover(query.Group), buyer.YearMonths,
                    top.Name);
            })
            .ToList();

        return new BuyerFlowDto(period.ToDto(), query.LostAfter, query.Group.ToString().ToLowerInvariant(),
            periodTurnover, summary, months, rows, query.Page, query.PageSize, total);
    }

    private static BuyerFlowGroupDto Summary(IReadOnlyList<Buyer> all, BuyerFlowGroup group)
    {
        var buyers = all.Where(buyer => buyer.Is(group)).ToList();
        return new BuyerFlowGroupDto(buyers.Count, buyers.Sum(buyer => buyer.Turnover(group)), null);
    }

    /// <summary>The page of the chosen group that matches the search, the biggest turnover first.</summary>
    private static IReadOnlyList<Buyer> Listed(IReadOnlyList<Buyer> all, GetBuyerFlowQuery query,
        IReadOnlyDictionary<string, string> codes, out int total)
    {
        var listed = all
            .Where(buyer => buyer.Is(query.Group)
                            && InsightNames.Matches(query.Search, buyer.Name, codes.GetValueOrDefault(buyer.Key)))
            .OrderByDescending(buyer => buyer.Turnover(query.Group)).ThenBy(buyer => buyer.Name, StringComparer.Ordinal)
            .ToList();
        total = listed.Count;
        return InsightPaging.Page(listed, query.Page, query.PageSize);
    }

    /// <summary>
    /// Every buyer that is new, returned or regular (bought in the period) or lost in it. A month counts as a purchase
    /// when the buyer has a dollar line in it; a buyer is lost in month L + lostAfter after its last purchase L, but
    /// only when that month is stored data's past (not after the newest stored month).
    /// </summary>
    private static IReadOnlyList<Buyer> Classify(SalesPeriod period, int lostAfter, IReadOnlyList<KeyMonthSum> buyers)
    {
        var result = new List<Buyer>();
        foreach (var sums in buyers.GroupBy(sum => sum.Key))
        {
            var byMonth = sums.GroupBy(sum => sum.Month).ToDictionary(month => month.Key, month => month.Sum(sum => sum.Dollars));
            var bought = byMonth.Keys.Order().ToList();
            var first = bought[0];
            var inPeriod = bought.Where(period.Contains).ToList();
            var lostMonth = bought[^1].AddMonths(lostAfter);
            var isLost = period.Contains(lostMonth) && lostMonth <= period.NewestStored;
            if (inPeriod.Count == 0 && !isLost)
                continue;

            var isNew = period.Contains(first);
            var earlier = inPeriod.Count == 0 ? null : bought.Where(month => month < inPeriod[0]).Cast<DateOnly?>().LastOrDefault();
            var isReturned = earlier is { } previous
                             && SalesPeriod.Number(inPeriod[0]) - SalesPeriod.Number(previous) - 1 >= lostAfter;
            var last = bought.Last(month => month <= period.To);
            var yearFrom = last.AddMonths(1 - YearMonths);
            var year = bought.Where(month => month >= yearFrom && month <= last).ToList();
            result.Add(new Buyer(sums.Key, InsightNames.Latest(sums), first, last, isLost ? lostMonth : null,
                isNew, isReturned, inPeriod.Count > 0 && !isNew && !isReturned && !isLost,
                inPeriod.Sum(month => byMonth[month]), year.Sum(month => byMonth[month]), year.Count));
        }

        return result;
    }

    private sealed record Buyer(string Key, string Name, DateOnly First, DateOnly Last, DateOnly? LostMonth,
        bool IsNew, bool IsReturned, bool IsRegular, decimal PeriodTurnover, decimal YearTurnover, int YearMonths)
    {
        public bool Is(BuyerFlowGroup group) => group switch
        {
            BuyerFlowGroup.New => IsNew,
            BuyerFlowGroup.Returned => IsReturned,
            BuyerFlowGroup.Lost => LostMonth is not null,
            _ => IsRegular,
        };

        public decimal Turnover(BuyerFlowGroup group) => group == BuyerFlowGroup.Lost ? YearTurnover : PeriodTurnover;
    }
}
