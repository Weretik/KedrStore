namespace Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

/// <param name="Stock">At the end of <paramref name="Month"/>.</param>
/// <param name="StockNow">At the end of the newest stored movement month (<paramref name="StockDate"/>), running or not.</param>
/// <param name="Status">`toOrder`, `slow`, `overYear`, `overbought`, `underbought` or `normal`.</param>
/// <param name="Months">The 24 months up to <paramref name="Month"/>, oldest first.</param>
/// <param name="Buyers">The 5 buyers that took the most over those months.</param>
public sealed record StockProductDto(
    string Code,
    string Name,
    string? Group,
    DateOnly Month,
    decimal Stock,
    decimal StockNow,
    DateOnly StockDate,
    decimal AveragePerMonth,
    decimal? MonthsOfCover,
    decimal? Price,
    decimal Dollars,
    DateOnly? LastSaleMonth,
    int MonthsWithoutSales,
    DateOnly? LastIncomingMonth,
    decimal? LastIncomingQuantity,
    string Status,
    StockRecommendationDto Recommendation,
    IReadOnlyList<StockProductMonthDto> Months,
    IReadOnlyList<StockProductBuyerDto> Buyers,
    decimal MedianPerMonth);

/// <param name="Kind">`doNotBuy` (until <paramref name="Until"/>, next batch at most <paramref name="Quantity"/>), `keepMinimum` (<paramref name="Quantity"/>), `sellOff`, `offer` or `none`.</param>
public sealed record StockRecommendationDto(string Kind, DateOnly? Until, decimal? Quantity);

/// <param name="In">Null when the month has no movement row for the code.</param>
public sealed record StockProductMonthDto(DateOnly Month, decimal Sold, decimal? In, decimal? Out, decimal? End);

public sealed record StockProductBuyerDto(string Name, decimal Quantity, DateOnly LastMonth);
