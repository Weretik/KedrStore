using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

/// <summary>Spec reports/002 R-19: classes, pareto curve and concentration from the grouped sums; pure.</summary>
public static class AbcCalculator
{
    public const decimal ClassALimit = 80m;
    public const decimal ClassBLimit = 95m;
    public const int ParetoPoints = 200;
    public const int TopBuyers = 5;
    private const int Top = 10;
    private const int Next = 40;

    private sealed record Ranked(int Rank, string Key, decimal Turnover, decimal Share, decimal CumulativeShare,
        AbcClass Class);

    /// <param name="sums">One row per key and month of the period and of its base, dollars only.</param>
    /// <param name="codes">Linked Admin codes by name key.</param>
    public static AbcDto Build(SalesPeriod period, GetSalesAbcQuery query, IReadOnlyList<KeyMonthSum> sums,
        IReadOnlyDictionary<string, string> codes)
    {
        var names = sums.GroupBy(sum => sum.Key).ToDictionary(group => group.Key, InsightNames.Latest);
        var current = Rank(sums.Where(sum => period.Contains(sum.Month))
            .GroupBy(sum => sum.Key)
            .Select(group => (group.Key, group.Sum(sum => sum.Dollars))), names);
        var turnover = current.Sum(row => row.Turnover);

        IReadOnlyList<Ranked>? lastYear = null;
        if (period.HasLastYear)
        {
            var baseMonths = period.BaseMonths.ToHashSet();
            lastYear = Rank(sums.Where(sum => baseMonths.Contains(sum.Month))
                .GroupBy(sum => sum.Key)
                .Select(group => (group.Key, group.Sum(sum => period.ScaleBase(sum.Month, sum.Dollars)))), names);
        }

        var lastYearClass = lastYear?.ToDictionary(row => row.Key, row => row.Class) ?? [];
        var chosen = current
            .Where(row => query.Class is null || row.Class == query.Class)
            .Where(row => InsightNames.Matches(query.Search, names[row.Key], codes.GetValueOrDefault(row.Key)))
            .ToList();
        var items = InsightPaging.Page(chosen, query.Page, query.PageSize)
            .Select(row => new AbcRowDto(row.Rank, row.Key, names[row.Key], codes.GetValueOrDefault(row.Key),
                row.Class.ToString(), row.Turnover, InsightPercent.Round(row.Share),
                InsightPercent.Round(row.CumulativeShare),
                lastYearClass.TryGetValue(row.Key, out var before) ? before.ToString() : null))
            .ToList();

        var buyers = query.Subject == DeviationSubject.Buyers;
        return new AbcDto(period.From, period.To, buyers ? "buyers" : "products",
            period.HasLastYear, turnover, lastYear?.Sum(row => row.Turnover),
            Enum.GetValues<AbcClass>().Select(item => Summary(current, item, turnover)).ToList(),
            SampleRanks(current.Count, ParetoPoints)
                .Select(rank => new AbcParetoPointDto(rank, InsightPercent.Round(current[rank - 1].CumulativeShare)))
                .ToList(),
            buyers ? Concentration(current, lastYear, names, codes) : null,
            items, query.Page, query.PageSize, chosen.Count);
    }

    /// <summary>
    /// Up to <paramref name="max"/> ranks from 1 to <paramref name="count"/> spread evenly, the first and the last
    /// always among them.
    /// </summary>
    public static IReadOnlyList<int> SampleRanks(int count, int max)
    {
        if (count <= max)
            return Enumerable.Range(1, count).ToList();
        return Enumerable.Range(0, max)
            .Select(index => 1 + (int)Math.Round((double)index * (count - 1) / (max - 1), MidpointRounding.AwayFromZero))
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Rows with a positive turnover, biggest first; a row is A while the share before it is under 80 %, B under 95 %,
    /// C after that. Rows with no turnover (or only returns) are not ranked.
    /// </summary>
    private static List<Ranked> Rank(IEnumerable<(string Key, decimal Turnover)> rows,
        IReadOnlyDictionary<string, string> names)
    {
        var positive = rows.Where(row => row.Turnover > 0m)
            .OrderByDescending(row => row.Turnover).ThenBy(row => names[row.Key], StringComparer.Ordinal)
            .ToList();
        var total = positive.Sum(row => row.Turnover);
        var ranked = new List<Ranked>(positive.Count);
        var before = 0m;
        foreach (var (key, turnover) in positive)
        {
            var shareBefore = before / total * 100m;
            var @class = shareBefore < ClassALimit ? AbcClass.A : shareBefore < ClassBLimit ? AbcClass.B : AbcClass.C;
            before += turnover;
            ranked.Add(new Ranked(ranked.Count + 1, key, turnover, turnover / total * 100m, before / total * 100m,
                @class));
        }

        return ranked;
    }

    private static AbcClassDto Summary(IReadOnlyList<Ranked> rows, AbcClass @class, decimal total)
    {
        var turnover = rows.Where(row => row.Class == @class).Sum(row => row.Turnover);
        return new AbcClassDto(@class.ToString(), rows.Count(row => row.Class == @class), turnover,
            InsightPercent.Of(turnover, total));
    }

    private static AbcConcentrationDto Concentration(IReadOnlyList<Ranked> rows, IReadOnlyList<Ranked>? lastYear,
        IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, string> codes)
    {
        decimal ShareOf(IEnumerable<Ranked> part) => InsightPercent.Round(part.Sum(row => row.Share));
        return new AbcConcentrationDto(
            ShareOf(rows.Take(Top)), ShareOf(rows.Skip(Top).Take(Next)), ShareOf(rows.Skip(Top + Next)),
            Math.Max(0, rows.Count - Top - Next),
            lastYear is null ? null : ShareOf(lastYear.Take(Top)),
            rows.Take(TopBuyers)
                .Select(row => new AbcTopBuyerDto(row.Key, names[row.Key], codes.GetValueOrDefault(row.Key),
                    row.Turnover, InsightPercent.Round(row.Share)))
                .ToList());
    }
}
