using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerFlow;

/// <summary>Spec reports/002 R-18: which buyers the page lists. A buyer can be in «new» or «returned» and in «lost».</summary>
public enum BuyerFlowGroup
{
    /// <summary>The first purchase of all time is in the period.</summary>
    New = 1,

    /// <summary>Bought in the period after a gap of at least «lostAfter» months without a purchase.</summary>
    Returned = 2,

    /// <summary>Became lost (no purchase for «lostAfter» months after its last one) in a month of the period.</summary>
    Lost = 3,

    /// <summary>Bought in the period and is none of the above.</summary>
    Regular = 4,
}

/// <summary>
/// R-18: buyers that came, came back, were lost or kept buying in the period of whole months from
/// <paramref name="From"/> to <paramref name="To"/>, over every stored month in dollars. A buyer is lost after
/// <paramref name="LostAfter"/> months without a purchase.
/// </summary>
public sealed record GetBuyerFlowQuery(
    DateOnly From,
    DateOnly To,
    int LostAfter = GetBuyerFlowValidator.DefaultLostAfter,
    BuyerFlowGroup Group = BuyerFlowGroup.New,
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<BuyerFlowDto>>, IInsightPeriodQuery, IInsightPageQuery;
