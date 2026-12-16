namespace Reports.Domain.SalesMonths;

/// <summary>
/// The dates a sales report covers, both inclusive; they lie in one calendar month, which is the report's month
/// (spec reports/001 R-1). A period shorter than its month is a part of the month, such as 1–16 December.
/// </summary>
public readonly record struct ReportPeriod
{
    private ReportPeriod(DateOnly from, DateOnly to)
    {
        From = from;
        To = to;
    }

    public DateOnly From { get; }
    public DateOnly To { get; }

    /// <summary>The first day of the report's month.</summary>
    public DateOnly Month => new(From.Year, From.Month, 1);

    public int Days => To.DayNumber - From.DayNumber + 1;
    public int DaysInMonth => DateTime.DaysInMonth(From.Year, From.Month);
    public bool IsWholeMonth => Days == DaysInMonth;

    public static DomainResult<ReportPeriod> Create(DateOnly from, DateOnly to)
    {
        if (to < from)
            return SalesMonthErrors.PeriodReversed();
        if (from.Year != to.Year || from.Month != to.Month)
            return SalesMonthErrors.PeriodSpansMonths();
        return new ReportPeriod(from, to);
    }

    public static ReportPeriod FromStorage(DateOnly from, DateOnly to) => new(from, to);
}
