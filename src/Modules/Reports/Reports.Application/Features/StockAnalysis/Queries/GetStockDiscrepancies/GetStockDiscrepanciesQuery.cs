using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

/// <summary>
/// Spec reports/003 S-15 «Розбіжності» over the window of <paramref name="Month"/>: codes whose movement «Расход»
/// differs from the sold quantity, in <paramref name="Direction"/> (default both).
/// </summary>
public sealed record GetStockDiscrepanciesQuery(
    DateOnly? Month = null,
    DiscrepancyDirection Direction = DiscrepancyDirection.All,
    string? Group = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<StockDiscrepanciesDto>>, IStockMonthQuery, IStockListQuery;

public enum DiscrepancyDirection
{
    All = 1,
    MoreOut = 2,
    MoreSold = 3,
}
