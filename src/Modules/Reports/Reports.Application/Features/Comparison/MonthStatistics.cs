namespace Reports.Application.Features.Comparison;

/// <summary>
/// R-23 (owner 2026-12-17): «зазвичай» is the median of the compared months, so one spike month does not lift it; the
/// average is shown next to it.
/// </summary>
public static class MonthStatistics
{
    /// <summary>The middle value; the mean of the two middle ones for an even count; zero for none.</summary>
    public static decimal Median(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0)
            return 0m;
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }

    /// <summary>The average; zero for none.</summary>
    public static decimal Mean(IEnumerable<decimal> values)
    {
        var list = values as IReadOnlyCollection<decimal> ?? values.ToList();
        return list.Count == 0 ? 0m : list.Average();
    }
}
