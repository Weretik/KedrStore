using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

/// <summary>S-20: the shared stock reads, the chosen month, then <see cref="SummaryCalculator"/>.</summary>
public sealed class GetStockSummaryHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockSummaryQuery, Result<StockSummaryDto>>
{
    public async ValueTask<Result<StockSummaryDto>> Handle(GetStockSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(SummaryCalculator.Build(scope.Value))
            : Result<StockSummaryDto>.NotFound(scope.Errors.ToArray());
    }
}
