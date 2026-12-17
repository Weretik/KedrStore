using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

/// <summary>S-18: the shared stock reads, the chosen month, then <see cref="TurnoverCalculator"/>.</summary>
public sealed class GetStockTurnoverHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockTurnoverQuery, Result<StockTurnoverDto>>
{
    public async ValueTask<Result<StockTurnoverDto>> Handle(GetStockTurnoverQuery query,
        CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(TurnoverCalculator.Build(scope.Value, query))
            : Result<StockTurnoverDto>.NotFound(scope.Errors.ToArray());
    }
}
