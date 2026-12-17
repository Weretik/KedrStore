using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

/// <summary>
/// Spec reports/003 S-12 «Залежі» at the end of <paramref name="Month"/> (default: the newest whole movement month):
/// the four cards, the window trend and the page of <paramref name="Mode"/> (no sale for at least
/// <paramref name="MinMonths"/> months, or more stock than a year of sales).
/// </summary>
public sealed record GetSlowStockQuery(
    DateOnly? Month = null,
    SlowMode Mode = SlowMode.NoSales,
    int MinMonths = 3,
    string? Group = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<SlowStockDto>>, IStockMonthQuery, IStockListQuery;

public enum SlowMode
{
    NoSales = 1,
    OverYear = 2,
}
