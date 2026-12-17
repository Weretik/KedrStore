using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

/// <summary>
/// Spec reports/003 S-20 «Склад: підсумок» at the end of <paramref name="Month"/> (default: the newest whole movement
/// month): the tiles, the window series, the groups with the longest cover, «що вирішити» and the top lists.
/// </summary>
public sealed record GetStockSummaryQuery(DateOnly? Month = null) : IQuery<Result<StockSummaryDto>>, IStockMonthQuery;
