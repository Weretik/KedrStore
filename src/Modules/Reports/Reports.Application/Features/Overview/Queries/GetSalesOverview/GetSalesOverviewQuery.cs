using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Overview.Queries.GetSalesOverview;

/// <summary>
/// R-14: the «Огляд» of the stored month <paramref name="Month"/> (any day of it) in dollars: the main figures, the
/// turnover by month, who gave growth and decline against <paramref name="Base"/>, buyers who stopped buying and new ones.
/// </summary>
public sealed record GetSalesOverviewQuery(DateOnly Month, ComparisonBase Base = ComparisonBase.Usual)
    : IQuery<Result<SalesOverviewDto>>;
