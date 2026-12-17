using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

/// <summary>
/// S-21: the shared stock reads, the chosen month, the buyers of the code's sales names over the 24 months (one grouped
/// read), then <see cref="StockProductCalculator"/>. 404 when the code has no movement and no sale.
/// </summary>
public sealed class GetStockProductHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockProductQuery, Result<StockProductDto>>
{
    public const string NotFound = "Цього коду немає ні в русі товарів, ні в продажах.";

    public async ValueTask<Result<StockProductDto>> Handle(GetStockProductQuery query,
        CancellationToken cancellationToken)
    {
        var data = await StockDataLoader.LoadAsync(db, cancellationToken);
        var scope = StockScope.For(data, query.Month);
        if (!scope.IsSuccess)
            return Result<StockProductDto>.NotFound(scope.Errors.ToArray());
        var code = StockCode.Create(query.Code).Value.Value;
        if (!data.Products.TryGetValue(code, out var series))
            return Result<StockProductDto>.NotFound(NotFound);

        var keys = data.CodeByKey.Where(pair => pair.Value == code).Select(pair => pair.Key).ToArray();
        var from = scope.Value.MonthDate.AddMonths(1 - StockProductCalculator.SeriesMonths);
        var to = scope.Value.MonthDate;
        var buyers = keys.Length == 0
            ? []
            : await db.SalesLines.AsNoTracking()
                .Where(line => keys.Contains(line.ProductKey) && line.Month >= from && line.Month <= to)
                .GroupBy(line => line.BuyerKey)
                .Select(group => new StockProductBuyerDto(group.Max(line => line.BuyerName)!,
                    group.Sum(line => line.Quantity), group.Max(line => line.Month)))
                .ToListAsync(cancellationToken);
        return Result.Success(StockProductCalculator.Build(scope.Value, series, buyers));
    }
}
