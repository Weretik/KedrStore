using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

/// <summary>S-12: the shared stock reads, the chosen month, then <see cref="SlowStockCalculator"/>.</summary>
public sealed class GetSlowStockHandler(IReadReportsDbContext db) : IQueryHandler<GetSlowStockQuery, Result<SlowStockDto>>
{
    public async ValueTask<Result<SlowStockDto>> Handle(GetSlowStockQuery query, CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(SlowStockCalculator.Build(scope.Value, query))
            : Result<SlowStockDto>.NotFound(scope.Errors.ToArray());
    }
}
