namespace Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

/// <param name="Slowest">The group with the longest cover (with sales); null when no group sells.</param>
public sealed record StockTurnoverDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> WindowMonths,
    TurnoverStoreDto Store,
    TurnoverSlowGroupsDto SlowGroups,
    TurnoverGroupDto? Slowest,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<TurnoverGroupDto> Groups);

/// <param name="SalesPerMonth">The average month of all sales dollars over the 12 months up to <c>M</c>.</param>
/// <param name="Months">Stock money ÷ that; null without sales.</param>
public sealed record TurnoverStoreDto(decimal StockDollars, decimal SalesPerMonth, decimal? Months, decimal? Days);

/// <summary>Groups whose stock lasts more than 3 months: how many and their stock money.</summary>
public sealed record TurnoverSlowGroupsDto(int Count, decimal StockDollars);

/// <param name="MonthsOfCover">Null when the group has stock and no sales.</param>
/// <param name="SlowDollars">Stock money of its codes without a sale for 3+ months.</param>
/// <param name="Trend">The cover of each window month (that month's end money ÷ its dollars; null without sales).</param>
public sealed record TurnoverGroupDto(
    string Group,
    int Products,
    decimal StockDollars,
    decimal SalesPerMonth,
    decimal? MonthsOfCover,
    decimal SlowDollars,
    IReadOnlyList<decimal?> Trend);
