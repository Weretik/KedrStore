using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

/// <summary>
/// Spec reports/002 R-19: products or buyers of the months <paramref name="From"/>–<paramref name="To"/> (any day of the
/// first and the last month) split into classes A, B and C by their share of the dollar turnover; for buyers also how
/// concentrated the turnover is. <paramref name="Class"/> null lists every class.
/// </summary>
public sealed record GetSalesAbcQuery(
    DateOnly From,
    DateOnly To,
    DeviationSubject Subject = DeviationSubject.Products,
    AbcClass? Class = null,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<AbcDto>>, IInsightPeriodQuery, IInsightPageQuery;

/// <summary>A: the rows that make the first 80 % of the turnover; B: up to 95 %; C: the rest.</summary>
public enum AbcClass
{
    A = 1,
    B = 2,
    C = 3,
}
