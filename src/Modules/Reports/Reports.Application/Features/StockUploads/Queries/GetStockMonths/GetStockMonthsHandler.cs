using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockUploads.Queries.GetStockMonths;

/// <summary>S-5: the shared stock reads (rows and resolved sales) and one projection of the stored months.</summary>
public sealed class GetStockMonthsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockMonthsQuery, Result<IReadOnlyList<StockMonthDto>>>
{
    public async ValueTask<Result<IReadOnlyList<StockMonthDto>>> Handle(GetStockMonthsQuery query,
        CancellationToken cancellationToken)
    {
        var stored = await db.StockMonths.AsNoTracking()
            .Select(month => new StoredStockMonth(month.Month, month.SourceName, month.SkippedRows,
                month.UpdatedAt ?? month.CreatedAt))
            .ToListAsync(cancellationToken);
        if (stored.Count == 0)
            return Result.Success<IReadOnlyList<StockMonthDto>>([]);
        var data = await StockDataLoader.LoadAsync(db, cancellationToken);
        return Result.Success(StockMonthChecks.Build(data, stored));
    }
}
