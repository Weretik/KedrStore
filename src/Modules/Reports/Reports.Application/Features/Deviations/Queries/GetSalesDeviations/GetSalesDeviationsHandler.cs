namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6: sums every product over all buyers for the chosen month and up to 12 other stored months (the nearest, before or after it) in one query,
/// then compares them in memory with <see cref="DeviationRules"/>.
/// </summary>
public sealed class GetSalesDeviationsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesDeviationsQuery, Result<SalesDeviationsDto>>
{
    public const int RareLimit = 300;

    public async ValueTask<Result<SalesDeviationsDto>> Handle(GetSalesDeviationsQuery query,
        CancellationToken cancellationToken)
    {
        var monthStart = new DateOnly(query.Month.Year, query.Month.Month, 1);
        var target = await db.SalesMonths.AsNoTracking()
            .Where(month => month.Month == monthStart)
            .Select(month => new { month.Month, month.PeriodFrom, month.PeriodTo })
            .FirstOrDefaultAsync(cancellationToken);
        if (target is null)
            return Result<SalesDeviationsDto>.NotFound("Цей місяць ще не завантажено.");
        var period = ReportPeriod.FromStorage(target.PeriodFrom, target.PeriodTo);

        // Owner 2026-12-16: «зазвичай» is made of the other stored months, the nearest first, so the first month of
        // the year is compared too. The list of stored months is short (one row a month).
        var earlier = (await db.SalesMonths.AsNoTracking()
                .Where(month => month.Month != monthStart)
                .Select(month => new { month.Month, month.PeriodFrom, month.PeriodTo })
                .ToListAsync(cancellationToken))
            .Select(month => ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo))
            .OrderBy(month => Math.Abs(MonthNumber(month.Month) - MonthNumber(monthStart)))
            .ThenBy(month => month.Month)
            .Take(DeviationRules.ComparedMonths)
            .OrderBy(month => month.Month)
            .ToList();

        var months = earlier.Select(month => month.Month).Append(monthStart).ToArray();
        var sums = await db.SalesLines.AsNoTracking()
            .Where(line => months.Contains(line.Month))
            .GroupBy(line => new { line.Month, line.ProductKey, line.Currency })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.ProductKey,
                group.Key.Currency,
                Name = group.Max(line => line.ProductName)!,
                Quantity = group.Sum(line => line.Quantity),
                Turnover = group.Sum(line => line.Turnover),
            })
            .ToListAsync(cancellationToken);

        var byTurnover = query.Measure == DeviationMeasure.Turnover;
        var series = sums
            .Select(sum => new MonthValue(sum.ProductKey, sum.Name, byTurnover ? sum.Currency.Value : null, sum.Month,
                byTurnover ? sum.Turnover : sum.Quantity))
            .GroupBy(value => (value.ProductKey, value.Currency))
            .ToList();
        var keys = series.Select(group => group.Key.ProductKey).Distinct().ToArray();
        var codes = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == NameLinkKind.Product && keys.Contains(link.NameKey) && link.TargetCode != null)
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode, cancellationToken);

        var share = DeviationRules.Share(period);
        var rows = series
            .Select(group =>
            {
                var previous = earlier
                    .Select(month => DeviationRules.ToWholeMonth(
                        group.Where(value => value.Month == month.Month).Sum(value => value.Amount), month))
                    .ToList();
                var current = group.Where(value => value.Month == monthStart).Sum(value => value.Amount);
                var trend = DeviationRules.Evaluate(previous, current, share, query.Threshold);
                return (Trend: trend, Row: new DeviationRowDto(group.Key.ProductKey,
                    group.OrderByDescending(value => value.Month).First().Name, codes.GetValueOrDefault(group.Key.ProductKey),
                    group.Key.Currency, trend.Usual, trend.Current, trend.Difference, trend.DifferencePercent,
                    trend.MonthsSold));
            })
            .ToList();

        var rare = rows.Where(row => row.Trend.Kind == TrendKind.Rare && row.Trend.Current > 0m)
            .Select(row => row.Row).OrderByDescending(row => row.Current).ThenBy(row => row.ProductName).ToList();
        return Result.Success(new SalesDeviationsDto(
            monthStart, period.From, period.To, period.IsWholeMonth,
            earlier.Select(month => month.Month).ToList(),
            query.Threshold, byTurnover ? "turnover" : "quantity",
            Pick(rows, TrendKind.Sagging).OrderBy(row => row.Difference).ToList(),
            Pick(rows, TrendKind.OverNorm).OrderByDescending(row => row.Difference).ToList(),
            rare.Take(RareLimit).ToList(),
            rare.Count));
    }

    private static int MonthNumber(DateOnly month) => month.Year * 12 + month.Month;

    private static IEnumerable<DeviationRowDto> Pick(IEnumerable<(Trend Trend, DeviationRowDto Row)> rows,
        TrendKind kind) => rows.Where(row => row.Trend.Kind == kind).Select(row => row.Row);

    private sealed record MonthValue(string ProductKey, string Name, string? Currency, DateOnly Month, decimal Amount);
}
