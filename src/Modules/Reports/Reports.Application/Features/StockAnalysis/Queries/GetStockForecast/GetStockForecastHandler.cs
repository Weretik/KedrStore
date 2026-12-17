using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

/// <summary>S-16, S-17: the shared stock reads, the base month before the target, then <see cref="ForecastCalculator"/>.</summary>
public sealed class GetStockForecastHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockForecastQuery, Result<StockForecastDto>>
{
    public async ValueTask<Result<StockForecastDto>> Handle(GetStockForecastQuery query,
        CancellationToken cancellationToken)
    {
        var data = await StockDataLoader.LoadAsync(db, cancellationToken);
        var scope = StockScope.ForTarget(data, query.Month);
        return scope.IsSuccess
            ? Result.Success(ForecastCalculator.Build(scope.Value, query))
            : Result<StockForecastDto>.NotFound(scope.Errors.ToArray());
    }
}
