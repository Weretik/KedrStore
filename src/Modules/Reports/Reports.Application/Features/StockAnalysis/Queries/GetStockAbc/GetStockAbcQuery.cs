using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

/// <summary>
/// Spec reports/003 S-19 «Товари: важливість × стабільність» at the end of <paramref name="Month"/>: the 3 × 3 matrix
/// and the page of codes of <paramref name="Class"/> and <paramref name="Stability"/> (null: all).
/// </summary>
public sealed record GetStockAbcQuery(
    DateOnly? Month = null,
    StockClass? Class = null,
    Stability? Stability = null,
    string? Group = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<StockAbcDto>>, IStockMonthQuery, IStockListQuery;

/// <summary>A: the codes that make the first 80 % of the 12 months' dollars; B: up to 95 %; C: the rest.</summary>
public enum StockClass
{
    A = 1,
    B = 2,
    C = 3,
}

/// <summary>Even: sold every month about the same; jumps: every month, but more or less; rare: 8+ months without a sale.</summary>
public enum Stability
{
    Even = 1,
    Jumps = 2,
    Rare = 3,
}
