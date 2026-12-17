namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

/// <summary>
/// «Склад: підсумок» at the end of <paramref name="Month"/>; <paramref name="WindowMonths"/> are the stored whole
/// movement months among the 12 up to it. Money in dollars at each code's price at <paramref name="Month"/>.
/// </summary>
/// <param name="StoreMonthsOfCover">The store's stock money ÷ its average monthly sales dollars (null without sales).</param>
public sealed record StockSummaryDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> WindowMonths,
    StockSummaryTilesDto Tiles,
    IReadOnlyList<StockSummaryPointDto> Series,
    IReadOnlyList<StockSummaryGroupDto> Groups,
    decimal? StoreMonthsOfCover,
    IReadOnlyList<StockSummaryActionDto> Actions,
    StockSummaryTopsDto Top);

public sealed record StockSummaryTilesDto(
    StockSummaryStockDto Stock,
    StockSummarySlowDto Slow,
    StockSummaryCountDto Underbought,
    StockSummaryCountDto Overbought);

/// <param name="ChangeFromPrevious">Percent against the previous window month (null when it is missing or 0).</param>
/// <param name="ChangeFromFirst">Percent against the first window month.</param>
public sealed record StockSummaryStockDto(decimal Dollars, decimal Pieces, decimal? ChangeFromPrevious,
    decimal? ChangeFromFirst);

/// <summary>Codes with stock and no sale for 3+ months (S-12 `noSales 3`).</summary>
/// <param name="Change">Percent of the money against the previous window month.</param>
/// <param name="IsWindowHighest">Whether the money is the highest of the window.</param>
public sealed record StockSummarySlowDto(int Count, decimal Dollars, decimal? Change, bool IsWindowHighest);

public sealed record StockSummaryCountDto(int Count, decimal Pieces, decimal Dollars);

/// <param name="StockPercent">Stock money as a percent of the first window month (null when that is 0).</param>
/// <param name="SalesPercent">Sales dollars as a percent of the first window month.</param>
public sealed record StockSummaryPointDto(DateOnly Month, decimal StockDollars, decimal SalesDollars,
    decimal? StockPercent, decimal? SalesPercent);

/// <param name="MonthsOfCover">Stock money ÷ average monthly sales dollars; null = stock without sales.</param>
public sealed record StockSummaryGroupDto(string Group, int Products, decimal StockDollars, decimal? MonthsOfCover);

/// <summary>
/// One «що вирішити» line. <paramref name="Kind"/>: `slowGroup` (the group with the longest cover over 6 months),
/// `overbought`, `slowOverYear` (no sale 12+ months), `slowMonths` (no sale 3–12 months), `underbought` (the biggest
/// example in <paramref name="Example"/>), `discrepancies` (the worst window month), `namesWithoutCode`.
/// </summary>
public sealed record StockSummaryActionDto(
    string Kind,
    int Count,
    decimal? Pieces,
    decimal? Dollars,
    string? Example,
    DateOnly? Month,
    decimal? MonthsOfCover);

/// <summary>The top 5 lists: slow by money, overbought by cover, underbought by lost pieces, discrepancies in `M`.</summary>
public sealed record StockSummaryTopsDto(
    IReadOnlyList<StockSummaryTopRowDto> Slow,
    IReadOnlyList<StockSummaryTopRowDto> Overbought,
    IReadOnlyList<StockSummaryTopRowDto> Underbought,
    IReadOnlyList<StockSummaryTopRowDto> Discrepancies);

/// <param name="Value">Slow: stock pieces; overbought: months of cover; underbought: lost pieces; discrepancies: out − sold.</param>
public sealed record StockSummaryTopRowDto(string Code, string Name, string? Group, decimal Value, decimal Dollars);
