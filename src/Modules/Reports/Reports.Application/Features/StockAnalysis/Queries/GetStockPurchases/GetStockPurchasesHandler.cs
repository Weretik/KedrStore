using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

/// <summary>S-11, S-13, S-14: the shared stock reads, the chosen month, then <see cref="PurchasesCalculator"/>.</summary>
public sealed class GetStockPurchasesHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockPurchasesQuery, Result<StockPurchasesDto>>
{
    public async ValueTask<Result<StockPurchasesDto>> Handle(GetStockPurchasesQuery query,
        CancellationToken cancellationToken)
    {
        var scope = StockScope.For(await StockDataLoader.LoadAsync(db, cancellationToken), query.Month);
        return scope.IsSuccess
            ? Result.Success(PurchasesCalculator.Build(scope.Value, query))
            : Result<StockPurchasesDto>.NotFound(scope.Errors.ToArray());
    }
}
