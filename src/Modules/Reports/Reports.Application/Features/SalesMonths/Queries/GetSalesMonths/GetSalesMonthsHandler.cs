using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <summary>
/// R-17: the stored months, the lines grouped by month in SQL, the distinct product name keys of each month and the
/// code resolver's reads (reports/003 S-6), each read once; nothing is tracked.
/// </summary>
public sealed class GetSalesMonthsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesMonthsQuery, Result<IReadOnlyList<SalesMonthDto>>>
{
    public async ValueTask<Result<IReadOnlyList<SalesMonthDto>>> Handle(GetSalesMonthsQuery query,
        CancellationToken cancellationToken)
    {
        var months = await db.SalesMonths.AsNoTracking()
            .Select(month => new StoredSalesMonth(month.Month, month.PeriodFrom, month.PeriodTo, month.SourceName,
                month.UpdatedAt ?? month.CreatedAt))
            .ToListAsync(cancellationToken);
        if (months.Count == 0)
            return Result.Success<IReadOnlyList<SalesMonthDto>>([]);

        var usd = CurrencyCode.Usd;
        var totals = await db.SalesLines.AsNoTracking()
            .GroupBy(line => line.Month)
            .Select(group => new SalesMonthTotals(group.Key, group.Count(),
                group.Select(line => line.BuyerKey).Distinct().Count(),
                group.Sum(line => line.Quantity),
                group.Sum(line => line.Currency == usd ? line.Turnover : 0m)))
            .ToListAsync(cancellationToken);
        var names = await db.SalesLines.AsNoTracking()
            .Select(line => new { line.Month, line.ProductKey })
            .Distinct()
            .Select(name => new SalesMonthName(name.Month, name.ProductKey))
            .ToListAsync(cancellationToken);
        var resolver = await StockDataLoader.LoadResolverAsync(db, cancellationToken);

        return Result.Success(SalesMonthRows.Build(months, totals, names, resolver));
    }
}
