using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

/// <summary>S-19: the shared stock reads, the chosen month, then <see cref="StockAbcCalculator"/>.</summary>
public sealed class GetStockAbcHandler(IReadReportsDbContext db) : IQueryHandler<GetStockAbcQuery, Result<StockAbcDto>>
{
    public async ValueTask<Result<StockAbcDto>> Handle(GetStockAbcQuery query, CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(StockAbcCalculator.Build(scope.Value, query))
            : Result<StockAbcDto>.NotFound(scope.Errors.ToArray());
    }
}
