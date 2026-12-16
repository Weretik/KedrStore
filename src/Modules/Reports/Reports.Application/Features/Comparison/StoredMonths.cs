namespace Reports.Application.Features.Comparison;

/// <summary>
/// The stored month a report is about and the months it is compared with: up to
/// <see cref="DeviationRules.ComparedMonths"/> other stored months, the nearest first (R-6), and the same month a year
/// earlier when it is stored (R-15). <see cref="All"/> is every stored month, oldest first.
/// </summary>
public sealed record MonthsToCompare(
    ReportPeriod Target,
    IReadOnlyList<ReportPeriod> Usual,
    ReportPeriod? LastYear,
    IReadOnlyList<ReportPeriod> All);

public static class StoredMonths
{
    /// <summary>Null when <paramref name="month"/> (any day of it) is not stored. One short read: a row a month.</summary>
    public static async Task<MonthsToCompare?> PickAsync(IReadReportsDbContext db, DateOnly month,
        CancellationToken cancellationToken)
    {
        var monthStart = new DateOnly(month.Year, month.Month, 1);
        var all = (await db.SalesMonths.AsNoTracking()
                .Select(stored => new { stored.PeriodFrom, stored.PeriodTo })
                .ToListAsync(cancellationToken))
            .Select(stored => ReportPeriod.FromStorage(stored.PeriodFrom, stored.PeriodTo))
            .OrderBy(stored => stored.Month)
            .ToList();
        var target = all.FirstOrDefault(stored => stored.Month == monthStart);
        if (target.Month != monthStart)
            return null;

        // Owner 2026-12-16: «зазвичай» is made of the other stored months, the nearest first, so the first month of
        // the year is compared too.
        var usual = all.Where(stored => stored.Month != monthStart)
            .OrderBy(stored => Math.Abs(Number(stored.Month) - Number(monthStart)))
            .ThenBy(stored => stored.Month)
            .Take(DeviationRules.ComparedMonths)
            .OrderBy(stored => stored.Month)
            .ToList();
        var lastYearMonth = monthStart.AddYears(-1);
        ReportPeriod? lastYear = all.Any(stored => stored.Month == lastYearMonth)
            ? all.First(stored => stored.Month == lastYearMonth)
            : null;
        return new MonthsToCompare(target, usual, lastYear, all);
    }

    private static int Number(DateOnly month) => month.Year * 12 + month.Month;
}
