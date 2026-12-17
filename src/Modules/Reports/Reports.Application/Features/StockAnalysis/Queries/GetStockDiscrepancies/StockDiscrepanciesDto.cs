namespace Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

/// <param name="ByMonth">Codes with a difference in each window month.</param>
public sealed record StockDiscrepanciesDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> WindowMonths,
    DiscrepancyCardsDto Cards,
    IReadOnlyList<DiscrepancyMonthDto> ByMonth,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<DiscrepancyRowDto> Rows);

/// <param name="WorstMonth">The window month with the most codes and its share (percent) of all code-months; null when none.</param>
public sealed record DiscrepancyCardsDto(DiscrepancyCountDto MoreOut, DiscrepancyCountDto MoreSold,
    DiscrepancyWorstMonthDto? WorstMonth);

/// <param name="Pieces">The total difference without its sign.</param>
public sealed record DiscrepancyCountDto(int Count, decimal Pieces, decimal Dollars);

public sealed record DiscrepancyWorstMonthDto(DateOnly Month, int Count, decimal Share);

public sealed record DiscrepancyMonthDto(DateOnly Month, int Count);

/// <param name="Differences">Out − sold of every window month (null when under 1 either way).</param>
/// <param name="Direction">`moreOut` or `moreSold` by the total.</param>
/// <param name="Reason">`soldWithoutOut`, `bigOutWithoutSale`, `moreOut` or `moreSold`.</param>
public sealed record DiscrepancyRowDto(
    string Code,
    string Name,
    string? Group,
    IReadOnlyList<decimal?> Differences,
    decimal Out,
    decimal Sold,
    decimal Difference,
    decimal Dollars,
    string Direction,
    string Reason);
