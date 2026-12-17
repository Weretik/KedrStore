using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

/// <summary>
/// Spec reports/003 S-18 «Оборотність» at the end of <paramref name="Month"/>: the store's cover, the groups over 3
/// months, the slowest group and the page of groups (<paramref name="Search"/> over the group name).
/// </summary>
public sealed record GetStockTurnoverQuery(
    DateOnly? Month = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<StockTurnoverDto>>, IStockMonthQuery, IInsightPageQuery;
