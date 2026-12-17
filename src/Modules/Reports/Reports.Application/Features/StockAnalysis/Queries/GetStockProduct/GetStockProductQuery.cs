namespace Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

/// <summary>
/// Spec reports/003 S-21: the «Склад» block of one product (1C code = Admin product id) at the end of
/// <paramref name="Month"/> (default: the newest whole movement month).
/// </summary>
public sealed record GetStockProductQuery(string Code, DateOnly? Month = null)
    : IQuery<Result<StockProductDto>>, Shared.Input.IStockMonthQuery;
