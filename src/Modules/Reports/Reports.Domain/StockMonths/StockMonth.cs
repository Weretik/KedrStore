using Reports.Domain.SalesMonths;
using Reports.Domain.StockMonths.Rows;

namespace Reports.Domain.StockMonths;

/// <summary>
/// One month of the 1C report «Ведомость по товарам» («Рух товарів», spec reports/003): its period, whether it is a
/// running (partial) month, the file it came from, how many rows the file had that could not be read, and its rows.
/// A new upload of the same month replaces it through <see cref="Replace"/> (S-4).
/// </summary>
public sealed class StockMonth : BaseAuditableEntity<StockMonthId>, IAggregateRoot
{
    public const int SourceNameMaxLength = 260;

    private readonly List<StockRow> _rows = [];

    private StockMonth() { }

    /// <summary>The first day of the month; one stored month per value.</summary>
    public DateOnly Month { get; private set; }
    public DateOnly PeriodFrom { get; private set; }
    public DateOnly PeriodTo { get; private set; }

    /// <summary>The period ends before the month's last day: a running month, never analysed as a whole month.</summary>
    public bool IsPartial { get; private set; }

    public string SourceName { get; private set; } = null!;
    public int SkippedRows { get; private set; }
    public IReadOnlyCollection<StockRow> Rows => _rows.AsReadOnly();

    public static DomainResult<StockMonth> Create(ReportPeriod period, string sourceName,
        IEnumerable<StockRowData> rows, int skippedRows, DateTimeOffset now)
    {
        var month = new StockMonth();
        var filled = month.Fill(period, sourceName, rows, skippedRows);
        if (filled.IsFailure)
            return filled.Error!;
        month.MarkAsCreated(now);
        return month;
    }

    /// <summary>S-4: the month's new report; nothing changes when it is refused.</summary>
    public DomainResult Replace(ReportPeriod period, string sourceName, IEnumerable<StockRowData> rows,
        int skippedRows, DateTimeOffset now)
    {
        if (period.Month != Month)
            return StockMonthErrors.OtherMonth();
        var filled = Fill(period, sourceName, rows, skippedRows);
        if (filled.IsFailure)
            return filled;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    private DomainResult Fill(ReportPeriod period, string sourceName, IEnumerable<StockRowData> rows, int skippedRows)
    {
        var source = (sourceName ?? string.Empty).Trim();
        if (source.Length > SourceNameMaxLength)
            return StockMonthErrors.SourceNameTooLong(source.Length);

        // S-1: the same code twice in one tab is one row with the sums; the first name and group stay.
        var merged = rows
            .GroupBy(row => row.Code)
            .Select(group => group.First() with
            {
                Start = group.Sum(row => row.Start),
                In = group.Sum(row => row.In),
                Out = group.Sum(row => row.Out),
                End = group.Sum(row => row.End),
            })
            .ToList();
        if (merged.Count == 0)
            return StockMonthErrors.RowsRequired();

        Month = period.Month;
        PeriodFrom = period.From;
        PeriodTo = period.To;
        IsPartial = !period.IsWholeMonth;
        SourceName = source;
        SkippedRows = Math.Max(0, skippedRows);
        _rows.Clear();
        _rows.AddRange(merged.Select(row => StockRow.Create(period.Month, row)));
        return DomainResult.Success();
    }
}
