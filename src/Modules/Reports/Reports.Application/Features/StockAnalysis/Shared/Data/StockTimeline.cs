namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>
/// Every calendar month from the first stored month (sales or movement) to the newest, without gaps; the analysis
/// works on month indexes into it, and a month that is not stored is simply zero.
/// </summary>
public sealed class StockTimeline
{
    private StockTimeline(IReadOnlyList<DateOnly> months) => Months = months;

    public IReadOnlyList<DateOnly> Months { get; }
    public int Count => Months.Count;
    public DateOnly this[int index] => Months[index];

    /// <summary>No stored month.</summary>
    public static readonly StockTimeline Empty = new([]);

    public static StockTimeline Between(DateOnly first, DateOnly last)
    {
        var months = new List<DateOnly>();
        for (var month = First(first); month <= First(last); month = month.AddMonths(1))
            months.Add(month);
        return new StockTimeline(months);
    }

    /// <summary>The index of a month (any day of it), or -1 outside the timeline.</summary>
    public int IndexOf(DateOnly month)
    {
        if (Count == 0)
            return -1;
        var first = Months[0];
        var index = (month.Year - first.Year) * 12 + month.Month - first.Month;
        return index >= 0 && index < Count ? index : -1;
    }

    public static DateOnly First(DateOnly day) => new(day.Year, day.Month, 1);
}
