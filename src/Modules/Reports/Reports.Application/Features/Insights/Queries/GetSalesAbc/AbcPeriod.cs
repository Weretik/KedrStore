using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

// TODO(merge): replace with Insights/Shared/SalesPeriod (spec reports/002 I-1, I-2) once both halves are merged.

/// <summary>
/// Spec reports/002 I-1, I-2: the whole calendar months of a period, the same months a year earlier (the base) and how
/// much of each base month counts. A base month counts as a whole month; when the period ends with a month still running,
/// the same month of the base is scaled to the running month's share of days.
/// </summary>
public sealed record AbcPeriod(
    IReadOnlyList<DateOnly> Months,
    IReadOnlyList<DateOnly> BaseMonths,
    bool HasLastYear,
    IReadOnlyDictionary<DateOnly, decimal> BaseFactors)
{
    public const int MaxMonths = 24;

    /// <summary>Calendar months from the month of <paramref name="from"/> to that of <paramref name="to"/>, both counted.</summary>
    public static int MonthCount(DateOnly from, DateOnly to) =>
        (to.Year * 12 + to.Month) - (from.Year * 12 + from.Month) + 1;

    /// <summary>Null when no month of the period is stored (404 by I-1).</summary>
    public static AbcPeriod? Pick(DateOnly from, DateOnly to, IReadOnlyList<ReportPeriod> stored)
    {
        var first = new DateOnly(from.Year, from.Month, 1);
        var months = Enumerable.Range(0, Math.Max(0, MonthCount(from, to))).Select(first.AddMonths).ToList();
        var byMonth = stored.ToDictionary(period => period.Month);
        if (!months.Any(byMonth.ContainsKey))
            return null;

        var baseMonths = months.Select(month => month.AddYears(-1)).ToList();
        var factors = new Dictionary<DateOnly, decimal>();
        foreach (var baseMonth in baseMonths.Where(byMonth.ContainsKey))
        {
            var period = byMonth[baseMonth];
            factors[baseMonth] = period.IsWholeMonth ? 1m : (decimal)period.DaysInMonth / period.Days;
        }

        if (byMonth.TryGetValue(months[^1], out var last) && !last.IsWholeMonth && factors.ContainsKey(baseMonths[^1]))
            factors[baseMonths[^1]] *= DeviationRules.Share(last);

        return new AbcPeriod(months, baseMonths, factors.Count > 0, factors);
    }

    /// <summary>How much of a base month's stored dollars count; 0 for a base month that is not stored.</summary>
    public decimal BaseFactor(DateOnly baseMonth) => BaseFactors.GetValueOrDefault(baseMonth);
}
