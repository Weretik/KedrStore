using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerFlow;

/// <summary>
/// R-18: new, returned, lost and regular buyers of the period in dollars. The summary and <c>Months</c> cover every
/// buyer; the search and the group narrow only <c>Rows</c> and <c>Total</c>. The sums of <c>Months</c> equal the new and
/// lost counts of the summary.
/// </summary>
/// <param name="Group"><c>new</c>, <c>returned</c>, <c>lost</c> or <c>regular</c>: what <c>Rows</c> lists.</param>
/// <param name="PeriodTurnover">Dollars of every buyer in the period.</param>
/// <param name="Rows">The page of the chosen group, the biggest turnover first.</param>
public sealed record BuyerFlowDto(
    SalesPeriodDto Period,
    int LostAfter,
    string Group,
    decimal PeriodTurnover,
    BuyerFlowSummaryDto Summary,
    IReadOnlyList<BuyerFlowMonthDto> Months,
    IReadOnlyList<BuyerFlowRowDto> Rows,
    int Page,
    int PageSize,
    int Total);

public sealed record BuyerFlowSummaryDto(BuyerFlowGroupDto New, BuyerFlowGroupDto Returned, BuyerFlowGroupDto Lost,
    BuyerFlowGroupDto Regular);

/// <param name="Turnover">New, returned, regular: dollars in the period; lost: dollars in the 12 months up to each
/// buyer's last purchase (what was lost).</param>
/// <param name="Share">Regular only: their turnover in percent of the period's turnover (one decimal); else null.</param>
public sealed record BuyerFlowGroupDto(int Count, decimal Turnover, decimal? Share);

/// <param name="New">Buyers whose first purchase of all time is this month.</param>
/// <param name="Lost">Buyers that became lost this month.</param>
public sealed record BuyerFlowMonthDto(DateOnly Month, int New, int Lost);

/// <param name="Code">The linked Admin client code, or null.</param>
/// <param name="FirstMonth">The first purchase of all time.</param>
/// <param name="LastMonth">The last purchase up to the period's end.</param>
/// <param name="LostMonth">The month the buyer became lost (in the «lost» list only), else null.</param>
/// <param name="Turnover">Dollars in the period; in the «lost» list, in the 12 months up to <c>LastMonth</c>.</param>
/// <param name="MonthsBought">Months with a purchase among the 12 up to <c>LastMonth</c>.</param>
/// <param name="TopProduct">Its biggest product by dollars in those 12 months, or null.</param>
public sealed record BuyerFlowRowDto(string Key, string Name, string? Code, DateOnly FirstMonth, DateOnly LastMonth,
    DateOnly? LostMonth, decimal Turnover, int MonthsBought, string? TopProduct);
