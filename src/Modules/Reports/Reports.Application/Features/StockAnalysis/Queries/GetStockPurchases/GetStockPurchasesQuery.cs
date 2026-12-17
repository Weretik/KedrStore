using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

/// <summary>
/// Spec reports/003 «Закупки» over the window of <paramref name="Month"/>: the three cards and the page of
/// <paramref name="Kind"/> — overbought (S-13), underbought (S-14) or «під замовлення» (S-11).
/// </summary>
public sealed record GetStockPurchasesQuery(
    DateOnly? Month = null,
    PurchaseKind Kind = PurchaseKind.Over,
    string? Group = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<StockPurchasesDto>>, IStockMonthQuery, IStockListQuery;

public enum PurchaseKind
{
    Over = 1,
    Under = 2,
    ToOrder = 3,
}
