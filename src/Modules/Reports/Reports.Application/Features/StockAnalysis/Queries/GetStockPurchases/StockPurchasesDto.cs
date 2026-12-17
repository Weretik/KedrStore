namespace Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

/// <summary>
/// «Закупки»: the cards of all three kinds and the page of the chosen kind (only that list is filled; the other two are
/// null). Window months are the stored whole movement months among the 12 up to <paramref name="Month"/>.
/// </summary>
public sealed record StockPurchasesDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> WindowMonths,
    PurchaseCardsDto Cards,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<OverboughtRowDto>? Over,
    IReadOnlyList<UnderboughtRowDto>? Under,
    IReadOnlyList<ToOrderRowDto>? ToOrder);

/// <param name="Over">Pieces: the extra stock; dollars: its money.</param>
/// <param name="Under">Pieces: what could have been sold; dollars: its money.</param>
/// <param name="ToOrder">Pieces: out in the window; dollars: the window's sales.</param>
public sealed record PurchaseCardsDto(PurchaseCountDto Over, PurchaseCountDto Under, PurchaseCountDto ToOrder);

public sealed record PurchaseCountDto(int Count, decimal Pieces, decimal Dollars);

/// <param name="AverageBefore">Sold per month over the 6 months before the incoming month.</param>
/// <param name="MonthsOfCover">The end stock ÷ that average.</param>
/// <param name="NextBatchMax">The next batch at most: 3 months of sales.</param>
public sealed record OverboughtRowDto(
    string Code,
    string Name,
    string? Group,
    DateOnly IncomingMonth,
    decimal Incoming,
    decimal AverageBefore,
    decimal End,
    decimal MonthsOfCover,
    decimal Extra,
    decimal ExtraDollars,
    decimal NextBatchMax);

/// <param name="Ends">The end stock of every window month (null when the month has no row for the code).</param>
/// <param name="KeepMinimum">The usual monthly sale (the median) to keep in stock.</param>
/// <param name="Average">Sold a month on average over 12 months; <c>Median</c> is the median month (R-23).</param>
public sealed record UnderboughtRowDto(
    string Code,
    string Name,
    string? Group,
    IReadOnlyList<DateOnly> ZeroMonths,
    IReadOnlyList<decimal?> Ends,
    decimal Average,
    decimal Lost,
    decimal LostDollars,
    decimal KeepMinimum,
    decimal Median);

/// <param name="Out">«Расход» of every window month (null without a row).</param>
/// <param name="ActiveMonths">Window months with an in or out.</param>
/// <param name="Dollars">Sales dollars over the window.</param>
public sealed record ToOrderRowDto(
    string Code,
    string Name,
    string? Group,
    IReadOnlyList<decimal?> Out,
    decimal OutTotal,
    int ActiveMonths,
    int StoredMonths,
    decimal Dollars);
