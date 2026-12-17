using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetYearOverYear;

/// <summary>Spec reports/002 R-17: which rows the page lists.</summary>
public enum YearOverYearGroup
{
    /// <summary>More than last year, and last year was more than zero.</summary>
    Growth = 1,

    /// <summary>Less than last year.</summary>
    Decline = 2,

    /// <summary>Nothing last year, something now («Нові цього року»).</summary>
    New = 3,

    /// <summary>Every row.</summary>
    All = 4,
}

/// <summary>
/// R-17: each product (or buyer) of the period of whole months from <paramref name="From"/> to <paramref name="To"/>
/// (any days of them) against the same months a year earlier, in dollars.
/// </summary>
public sealed record GetYearOverYearQuery(
    DateOnly From,
    DateOnly To,
    DeviationSubject Subject = DeviationSubject.Products,
    YearOverYearGroup Group = YearOverYearGroup.All,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<YearOverYearDto>>, IInsightPeriodQuery, IInsightPageQuery;
