using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

/// <summary>
/// Spec reports/002 R-20: when each product sells best over the calendar year, from every whole stored month in dollars;
/// <paramref name="OnlySeasonal"/> lists the seasonal products only.
/// </summary>
public sealed record GetSalesSeasonalityQuery(
    bool OnlySeasonal = true,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize) : IQuery<Result<SeasonalityDto>>, IInsightPageQuery;
