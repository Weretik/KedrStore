using Reports.Domain.SalesMonths.Lines;

namespace Reports.Domain.SalesMonths;

/// <summary>
/// One month of the 1C report «Покупатель - Товар» (spec reports/001): its period, the file it came from, and its
/// lines. A new upload of the same month replaces every line through <see cref="Replace"/> (R-4).
/// </summary>
public sealed class SalesMonth : BaseAuditableEntity<SalesMonthId>, IAggregateRoot
{
    public const int SourceNameMaxLength = 260;

    private readonly List<SalesLine> _lines = [];

    private SalesMonth() { }

    /// <summary>The first day of the month; one stored month per value.</summary>
    public DateOnly Month { get; private set; }
    public DateOnly PeriodFrom { get; private set; }
    public DateOnly PeriodTo { get; private set; }
    public string SourceName { get; private set; } = null!;
    public IReadOnlyCollection<SalesLine> Lines => _lines.AsReadOnly();

    public ReportPeriod Period => ReportPeriod.FromStorage(PeriodFrom, PeriodTo);

    public static DomainResult<SalesMonth> Create(ReportPeriod period, string sourceName,
        IEnumerable<SalesLineData> lines, DateTimeOffset now)
    {
        var month = new SalesMonth();
        var filled = month.Fill(period, sourceName, lines);
        if (filled.IsFailure)
            return filled.Error!;
        month.MarkAsCreated(now);
        return month;
    }

    /// <summary>R-4: the month's new report; nothing changes when it is refused.</summary>
    public DomainResult Replace(ReportPeriod period, string sourceName, IEnumerable<SalesLineData> lines,
        DateTimeOffset now)
    {
        if (period.Month != Month)
            return SalesMonthErrors.PeriodSpansMonths();
        var filled = Fill(period, sourceName, lines);
        if (filled.IsFailure)
            return filled;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    private DomainResult Fill(ReportPeriod period, string sourceName, IEnumerable<SalesLineData> lines)
    {
        var source = (sourceName ?? string.Empty).Trim();
        if (source.Length > SourceNameMaxLength)
            return SalesMonthErrors.SourceNameTooLong(source.Length);

        // R-3: the same product of the same buyer twice in one file is one line with the sums.
        var merged = lines
            .GroupBy(line => (BuyerKey: line.Buyer.Key, ProductKey: line.Product.Key, line.Currency))
            .Select(group => group.First() with
            {
                Quantity = group.Sum(line => line.Quantity),
                Turnover = group.Sum(line => line.Turnover),
            })
            .ToList();
        if (merged.Count == 0)
            return SalesMonthErrors.LinesRequired();

        Month = period.Month;
        PeriodFrom = period.From;
        PeriodTo = period.To;
        SourceName = source;
        _lines.Clear();
        _lines.AddRange(merged.Select(line => SalesLine.Create(period.Month, line)));
        return DomainResult.Success();
    }
}
