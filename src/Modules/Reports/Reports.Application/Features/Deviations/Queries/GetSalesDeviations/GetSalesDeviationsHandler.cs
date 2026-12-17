using Reports.Application.Features.Comparison;
using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6, R-15: sums every product (or buyer) for the chosen month and the months it is compared with in one query,
/// then compares them in memory with <see cref="DeviationRules"/>. Turnover counts dollars only (owner 2026-12-16).
/// </summary>
public sealed class GetSalesDeviationsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesDeviationsQuery, Result<SalesDeviationsDto>>
{
    public const int RareLimit = 300;

    public async ValueTask<Result<SalesDeviationsDto>> Handle(GetSalesDeviationsQuery query,
        CancellationToken cancellationToken)
    {
        var picked = await StoredMonths.PickAsync(db, query.Month, cancellationToken);
        if (picked is null)
            return Result<SalesDeviationsDto>.NotFound("Цей місяць ще не завантажено.");
        var lastYear = query.Base == ComparisonBase.LastYear;
        if (lastYear && picked.LastYear is null)
            return Result<SalesDeviationsDto>.NotFound("Того самого місяця минулого року ще не завантажено.");
        var target = picked.Target;
        IReadOnlyList<ReportPeriod> compared = lastYear ? [picked.LastYear!.Value] : picked.Usual;

        var byTurnover = query.Measure == DeviationMeasure.Turnover;
        var buyers = query.Subject == DeviationSubject.Buyers;
        var months = compared.Select(month => month.Month).Append(target.Month).ToArray();
        var lines = db.SalesLines.AsNoTracking().Where(line => months.Contains(line.Month));
        if (byTurnover)
            lines = lines.Where(line => line.Currency == CurrencyCode.Usd);
        var sums = await (buyers
                ? lines.Select(line => new { line.Month, Key = line.BuyerKey, Name = line.BuyerName, line.Quantity, line.Turnover })
                : lines.Select(line => new { line.Month, Key = line.ProductKey, Name = line.ProductName, line.Quantity, line.Turnover }))
            .GroupBy(line => new { line.Month, line.Key })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.Key,
                Name = group.Max(line => line.Name)!,
                Amount = byTurnover ? group.Sum(line => line.Turnover) : group.Sum(line => line.Quantity),
            })
            .ToListAsync(cancellationToken);

        var series = sums.GroupBy(sum => sum.Key).ToList();
        var keys = series.Select(group => group.Key).ToArray();
        var kind = buyers ? NameLinkKind.Buyer : NameLinkKind.Product;
        var codes = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && keys.Contains(link.NameKey) && link.TargetCode != null)
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode, cancellationToken);

        var stockOut = buyers ? StockOutMarks.None : await LoadStockOutAsync(target.Month, cancellationToken);
        var share = DeviationRules.Share(target);
        var currency = byTurnover ? CurrencyCode.UsdCode : null;
        var rows = series
            .Select(group =>
            {
                var previous = compared
                    .Select(month => DeviationRules.ToWholeMonth(
                        group.Where(sum => sum.Month == month.Month).Sum(sum => sum.Amount), month))
                    .ToList();
                var current = group.Where(sum => sum.Month == target.Month).Sum(sum => sum.Amount);
                var trend = lastYear
                    ? DeviationRules.EvaluateAgainstLastYear(previous[0], current, share, query.Threshold)
                    : DeviationRules.Evaluate(previous, current, share, query.Threshold);
                return (Trend: trend, Row: new DeviationRowDto(group.Key,
                    group.OrderByDescending(sum => sum.Month).First().Name, codes.GetValueOrDefault(group.Key),
                    currency, trend.Usual, trend.Current, trend.Difference, trend.DifferencePercent, trend.MonthsSold,
                    stockOut.WasOut(group.Key), trend.Mean));
            })
            .ToList();

        var rare = rows.Where(row => row.Trend.Kind == TrendKind.Rare && row.Trend.Current > 0m)
            .Select(row => row.Row).OrderByDescending(row => row.Current).ThenBy(row => row.Name).ToList();
        return Result.Success(new SalesDeviationsDto(
            target.Month, target.From, target.To, target.IsWholeMonth,
            compared.Select(month => month.Month).ToList(),
            query.Threshold, byTurnover ? "turnover" : "quantity", buyers ? "buyers" : "products",
            lastYear ? "lastYear" : "usual",
            Pick(rows, TrendKind.Sagging).OrderBy(row => row.Difference).ToList(),
            Pick(rows, TrendKind.OverNorm).OrderByDescending(row => row.Difference).ToList(),
            rare.Take(RareLimit).ToList(),
            rare.Count));
    }

    /// <summary>R-22: the movement of the chosen month, only when that month is uploaded.</summary>
    private async Task<StockOutMarks> LoadStockOutAsync(DateOnly month, CancellationToken cancellationToken)
    {
        var stocks = await db.StockRows.AsNoTracking()
            .Where(row => row.Month == month)
            .Select(row => new MonthStock(row.Code, row.Start, row.End))
            .ToListAsync(cancellationToken);
        if (stocks.Count == 0)
            return StockOutMarks.None;
        var resolver = await StockDataLoader.LoadResolverAsync(db, cancellationToken);
        return StockOutMarks.Create(resolver, stocks);
    }

    private static IEnumerable<DeviationRowDto> Pick(IEnumerable<(Trend Trend, DeviationRowDto Row)> rows,
        TrendKind kind) => rows.Where(row => row.Trend.Kind == kind).Select(row => row.Row);
}
