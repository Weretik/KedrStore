using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Insights.Shared;

/// <summary>
/// Spec reports/002 I-1, I-2: a period of whole calendar months (<see cref="From"/> to <see cref="To"/>, first days),
/// its base (the same months a year earlier) and the stored months the answer relies on. Months of the period that are
/// not stored count as zero. When the period ends with a month still running, that month of the base is scaled to the
/// same share of days (<see cref="ScaleBase"/>).
/// </summary>
public sealed class SalesPeriod
{
    public const int MaxMonths = 24;

    private readonly Dictionary<DateOnly, ReportPeriod> _stored;

    private SalesPeriod(DateOnly from, DateOnly to, IReadOnlyList<ReportPeriod> stored)
    {
        From = from;
        To = to;
        Stored = stored;
        _stored = stored.ToDictionary(period => period.Month);
        Months = Enumerable.Range(0, MonthCount(from, to)).Select(index => from.AddMonths(index)).ToList();
        BaseMonths = Months.Select(month => month.AddYears(-1)).ToList();
        HasLastYear = BaseMonths.Any(IsStored);
        Running = _stored.TryGetValue(to, out var last) && !last.IsWholeMonth ? last : null;
    }

    /// <summary>The first day of the period's first month.</summary>
    public DateOnly From { get; }

    /// <summary>The first day of the period's last month.</summary>
    public DateOnly To { get; }

    public DateOnly BaseFrom => From.AddYears(-1);
    public DateOnly BaseTo => To.AddYears(-1);

    /// <summary>Every month of the period, oldest first, stored or not.</summary>
    public IReadOnlyList<DateOnly> Months { get; }

    /// <summary>The same months a year earlier, in the same order as <see cref="Months"/>.</summary>
    public IReadOnlyList<DateOnly> BaseMonths { get; }

    /// <summary>Every stored month of the module (not only of the period), oldest first.</summary>
    public IReadOnlyList<ReportPeriod> Stored { get; }

    public DateOnly NewestStored => Stored[^1].Month;

    /// <summary>I-2: at least one month of the base is stored.</summary>
    public bool HasLastYear { get; }

    /// <summary>The period's last month when it is stored and its stored period ends before the month's last day.</summary>
    public ReportPeriod? Running { get; }

    /// <summary>Null when no month of the period is stored (the queries answer 404).</summary>
    /// <param name="from">Any day of the first month.</param>
    /// <param name="to">Any day of the last month.</param>
    /// <param name="stored">Every stored month, in any order.</param>
    public static SalesPeriod? Create(DateOnly from, DateOnly to, IReadOnlyList<ReportPeriod> stored)
    {
        var period = new SalesPeriod(MonthOf(from), MonthOf(to), stored.OrderBy(month => month.Month).ToList());
        return period.Months.Any(period.IsStored) ? period : null;
    }

    /// <summary>One short read (<see cref="LoadStoredAsync"/>), then <see cref="Create"/>.</summary>
    public static async Task<SalesPeriod?> LoadAsync(IReadReportsDbContext db, DateOnly from, DateOnly to,
        CancellationToken cancellationToken) =>
        Create(from, to, await LoadStoredAsync(db, cancellationToken));

    /// <summary>Every stored month, oldest first; one short read, a row a stored month.</summary>
    public static async Task<IReadOnlyList<ReportPeriod>> LoadStoredAsync(IReadReportsDbContext db,
        CancellationToken cancellationToken) =>
        (await db.SalesMonths.AsNoTracking()
            .Select(month => new { month.PeriodFrom, month.PeriodTo })
            .ToListAsync(cancellationToken))
        .Select(month => ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo))
        .OrderBy(period => period.Month)
        .ToList();

    public static DateOnly MonthOf(DateOnly day) => new(day.Year, day.Month, 1);

    /// <summary>How many calendar months the period from the month of <paramref name="from"/> to that of <paramref name="to"/> holds.</summary>
    public static int MonthCount(DateOnly from, DateOnly to) => Number(to) - Number(from) + 1;

    /// <summary>A running month number: months since year 0, so that differences are months.</summary>
    public static int Number(DateOnly month) => month.Year * 12 + month.Month - 1;

    public bool Contains(DateOnly month) => month >= From && month <= To;

    public bool IsStored(DateOnly month) => _stored.ContainsKey(MonthOf(month));

    /// <summary>
    /// A base month's value as the base of this period: the base of a running last month is its whole-month value
    /// cut to the running month's share of days; every other month is as stored.
    /// </summary>
    public decimal ScaleBase(DateOnly baseMonth, decimal value)
    {
        if (Running is not { } running || baseMonth != running.Month.AddYears(-1))
            return value;
        var whole = _stored.TryGetValue(baseMonth, out var stored) ? DeviationRules.ToWholeMonth(value, stored) : value;
        return Math.Round(whole * DeviationRules.Share(running), 2);
    }

    public SalesPeriodDto ToDto() => new(From, To, BaseFrom, BaseTo, HasLastYear, Running?.To);
}

/// <param name="From">The first day of the first month.</param>
/// <param name="To">The first day of the last month.</param>
/// <param name="BaseFrom">The same as <paramref name="From"/> a year earlier.</param>
/// <param name="BaseTo">The same as <paramref name="To"/> a year earlier.</param>
/// <param name="HasLastYear">A month of the base is stored; without it the base figures are null.</param>
/// <param name="RunningUntil">The last stored day of the last month when that month is still running, else null.</param>
public sealed record SalesPeriodDto(DateOnly From, DateOnly To, DateOnly BaseFrom, DateOnly BaseTo, bool HasLastYear,
    DateOnly? RunningUntil);
