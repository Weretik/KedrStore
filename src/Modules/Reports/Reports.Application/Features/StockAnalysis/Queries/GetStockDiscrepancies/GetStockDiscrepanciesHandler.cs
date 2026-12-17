using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

/// <summary>S-15: the shared stock reads, the chosen month, then <see cref="DiscrepanciesCalculator"/>.</summary>
public sealed class GetStockDiscrepanciesHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockDiscrepanciesQuery, Result<StockDiscrepanciesDto>>
{
    public async ValueTask<Result<StockDiscrepanciesDto>> Handle(GetStockDiscrepanciesQuery query,
        CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(DiscrepanciesCalculator.Build(scope.Value, query))
            : Result<StockDiscrepanciesDto>.NotFound(scope.Errors.ToArray());
    }
}
