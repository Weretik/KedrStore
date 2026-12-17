using BuildingBlocks.Application.Text;
using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

// TODO(merge): replace with Insights/Shared/KeyMonthSum.
/// <summary>One product or buyer in one month (of the period or of its base): its dollars.</summary>
public sealed record AbcSum(DateOnly Month, string Key, string Name, decimal Turnover);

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

    public static AbcDto Build(AbcPeriod period, DeviationSubject subject, AbcClass? @class, string? search, int page,
        int pageSize, IReadOnlyList<AbcSum> sums, IReadOnlyDictionary<string, string> codes)
    {
        var months = period.Months.ToHashSet();
        var names = sums.GroupBy(sum => sum.Key)
            .ToDictionary(group => group.Key, group => group.MaxBy(sum => sum.Month)!.Name);
        var current = Rank(sums.Where(sum => months.Contains(sum.Month))
            .GroupBy(sum => sum.Key)
            .Select(group => (group.Key, group.Sum(sum => sum.Turnover))), names);
        var turnover = current.Sum(row => row.Turnover);

        IReadOnlyList<Ranked>? lastYear = null;
        if (period.HasLastYear)
        {
            var baseMonths = period.BaseMonths.ToHashSet();
            lastYear = Rank(sums.Where(sum => baseMonths.Contains(sum.Month))
                .GroupBy(sum => sum.Key)
                .Select(group => (group.Key, group.Sum(sum => sum.Turnover * period.BaseFactor(sum.Month)))), names);
        }

        var lastYearClass = lastYear?.ToDictionary(row => row.Key, row => row.Class) ?? [];
        var words = SearchWords.Words(search);
        var chosen = current
            .Where(row => @class is null || row.Class == @class)
            .Where(row => Matches(names[row.Key], codes.GetValueOrDefault(row.Key), words))
            .ToList();
        var items = chosen.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(row => new AbcRowDto(row.Rank, row.Key, names[row.Key], codes.GetValueOrDefault(row.Key),
                row.Class.ToString(), row.Turnover, Round(row.Share), Round(row.CumulativeShare),
                lastYearClass.TryGetValue(row.Key, out var before) ? before.ToString() : null))
            .ToList();

        return new AbcDto(period.Months[0], period.Months[^1],
            subject == DeviationSubject.Buyers ? "buyers" : "products",
            period.HasLastYear, turnover, lastYear?.Sum(row => row.Turnover),
            Enum.GetValues<AbcClass>().Select(item => Summary(current, item, turnover)).ToList(),
            SampleRanks(current.Count, ParetoPoints)
                .Select(rank => new AbcParetoPointDto(rank, Round(current[rank - 1].CumulativeShare)))
                .ToList(),
            subject == DeviationSubject.Buyers ? Concentration(current, lastYear, names, codes) : null,
            items, page, pageSize, chosen.Count);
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
            total == 0m ? 0m : Round(turnover / total * 100m));
    }

    private static AbcConcentrationDto Concentration(IReadOnlyList<Ranked> rows, IReadOnlyList<Ranked>? lastYear,
        IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, string> codes)
    {
        decimal ShareOf(IEnumerable<Ranked> part) => Round(part.Sum(row => row.Share));
        return new AbcConcentrationDto(
            ShareOf(rows.Take(Top)), ShareOf(rows.Skip(Top).Take(Next)), ShareOf(rows.Skip(Top + Next)),
            Math.Max(0, rows.Count - Top - Next),
            lastYear is null ? null : ShareOf(lastYear.Take(Top)),
            rows.Take(TopBuyers)
                .Select(row => new AbcTopBuyerDto(row.Key, names[row.Key], codes.GetValueOrDefault(row.Key),
                    row.Turnover, Round(row.Share)))
                .ToList());
    }

    // TODO(merge): replace with the Insights/Shared names helper (I-3).
    /// <summary>Every word of the search is in the name or in the code, case ignored.</summary>
    private static bool Matches(string name, string? code, IReadOnlyList<string> words) =>
        words.All(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)
            || (code?.Contains(word, StringComparison.OrdinalIgnoreCase) ?? false));

    private static decimal Round(decimal value) => Math.Round(value, 2);
}
