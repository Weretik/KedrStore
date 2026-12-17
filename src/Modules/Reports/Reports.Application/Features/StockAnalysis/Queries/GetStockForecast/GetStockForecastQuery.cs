using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

/// <summary>
/// Spec reports/003 S-17 «Що закупити» for <paramref name="Month"/>, the month to buy for (default: the month after the
/// newest whole movement month), keeping <paramref name="Cover"/> months of stock (1–3); with the seasonality of S-16.
/// </summary>
public sealed record GetStockForecastQuery(
    DateOnly? Month = null,
    int Cover = 1,
    string? Group = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<StockForecastDto>>, IStockMonthQuery, IStockListQuery;
