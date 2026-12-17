namespace Reports.Application.Features.Comparison;

public enum TrendKind
{
    Normal,
    Sagging,
    OverNorm,
    Rare,
}

/// <param name="Usual">The median of the compared months (R-23), scaled to this month's period.</param>
/// <param name="DifferencePercent">Null when the usual value is zero.</param>
/// <param name="Mean">The average of the compared months, scaled the same way; shown next to «зазвичай».</param>
public sealed record Trend(TrendKind Kind, decimal Usual, decimal Current, decimal Difference,
    decimal? DifferencePercent, int MonthsSold, decimal Mean);

/// <summary>R-6, R-15: how one product or buyer of one month compares with the other stored months or with last year.</summary>
public static class DeviationRules
{
    /// <summary>At most this many other stored months, the nearest to the chosen one, make «зазвичай».</summary>
    public const int ComparedMonths = 12;

    /// <param name="previous">One value per compared stored month, zero when nothing sold, each scaled to a whole month.</param>
    /// <param name="current">This month's value as the report has it.</param>
    /// <param name="share">This month's period as a part of the month: 16 of 31 days is 16/31.</param>
    public static Trend Evaluate(IReadOnlyList<decimal> previous, decimal current, decimal share, int thresholdPercent)
    {
        var sold = previous.Count(value => value != 0m);
        var usual = Math.Round(MonthStatistics.Median(previous) * share, 2);
        var mean = Math.Round(MonthStatistics.Mean(previous) * share, 2);
        var difference = current - usual;
        decimal? percent = usual == 0m ? null : Math.Round(difference / usual * 100m, 1);

        var kind = TrendKind.Rare;
        if (IsRegular(previous.Count, sold) && usual > 0m)
        {
            var threshold = thresholdPercent / 100m;
            kind = current <= usual * (1m - threshold) ? TrendKind.Sagging
                : current >= usual * (1m + threshold) ? TrendKind.OverNorm
                : TrendKind.Normal;
        }

        return new Trend(kind, usual, current, difference, percent, sold, mean);
    }

    /// <summary>
    /// R-15: the same month a year earlier is «зазвичай»: its whole-month value scaled to this month's period. A
    /// product or buyer that had nothing then is new for this comparison (rare).
    /// </summary>
    public static Trend EvaluateAgainstLastYear(decimal lastYear, decimal current, decimal share, int thresholdPercent)
    {
        var usual = Math.Round(lastYear * share, 2);
        var difference = current - usual;
        decimal? percent = usual == 0m ? null : Math.Round(difference / usual * 100m, 1);
        var kind = TrendKind.Rare;
        if (usual > 0m)
        {
            var threshold = thresholdPercent / 100m;
            kind = current <= usual * (1m - threshold) ? TrendKind.Sagging
                : current >= usual * (1m + threshold) ? TrendKind.OverNorm
                : TrendKind.Normal;
        }

        return new Trend(kind, usual, current, difference, percent, lastYear > 0m ? 1 : 0, usual);
    }

    /// <summary>Sold in at least half of the compared months, and in at least two of them.</summary>
    public static bool IsRegular(int months, int monthsSold) => monthsSold >= 2 && monthsSold * 2 >= months;

    /// <summary>A month's value as if its period were the whole month.</summary>
    public static decimal ToWholeMonth(decimal value, ReportPeriod period) =>
        period.IsWholeMonth ? value : value * period.DaysInMonth / period.Days;

    public static decimal Share(ReportPeriod period) => (decimal)period.Days / period.DaysInMonth;
}
