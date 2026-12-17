namespace Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

/// <param name="Month">The analysed month <c>M</c>.</param>
/// <param name="SeriesMonths">The 24 months of each row's <c>sold</c>, oldest first.</param>
/// <param name="UsualDollars">The average of <paramref name="Trend"/> (the dashed «зазвичай» line).</param>
public sealed record SlowStockDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> WindowMonths,
    IReadOnlyList<DateOnly> SeriesMonths,
    SlowCardsDto Cards,
    IReadOnlyList<SlowTrendDto> Trend,
    decimal UsualDollars,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<SlowRowDto> Rows);

public sealed record SlowCardsDto(SlowCountDto NoSales3, SlowCountDto NoSales6, SlowCountDto NoSales12,
    SlowCountDto OverYear);

public sealed record SlowCountDto(int Count, decimal Pieces, decimal Dollars);

/// <summary>Stock without a sale in 3 months at the end of a window month: money at <c>M</c>'s prices and codes.</summary>
public sealed record SlowTrendDto(DateOnly Month, decimal Dollars, int Count);

/// <param name="Action">`sellOff` (no sale for 12+ months), `offer` (to the buyers who took it), `doNotBuy` (over a year of stock).</param>
/// <param name="IncomingWithoutSales">An incoming batch in the 12 months up to <c>M</c> while nothing sold.</param>
public sealed record SlowRowDto(
    string Code,
    string Name,
    string? Group,
    decimal Stock,
    decimal Dollars,
    decimal? Price,
    DateOnly? LastSaleMonth,
    int MonthsWithoutSales,
    decimal AveragePerMonth,
    decimal? MonthsOfCover,
    DateOnly? LastIncomingMonth,
    decimal? LastIncomingQuantity,
    bool IncomingWithoutSales,
    string Action,
    IReadOnlyList<decimal> Sold,
    decimal MedianPerMonth);
