namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>A stored movement month: its period and whether it is running (S-5).</summary>
public sealed record StockMonthInfo(DateOnly Month, DateOnly PeriodFrom, DateOnly PeriodTo, bool IsPartial);

/// <summary>A stored sales month: whether its period is the whole month (S-16 uses whole months only).</summary>
public sealed record SalesMonthInfo(DateOnly Month, bool IsWhole);

/// <summary>A movement row as the analysis reads it (one per code and stored month).</summary>
public sealed record StockRowRecord(DateOnly Month, string Code, string Name, string? Group, decimal Start,
    decimal In, decimal Out, decimal End);

/// <summary>One sales product name in one month, grouped in SQL: every line's quantity, dollars and dollar quantity.</summary>
public sealed record SalesNameSum(string Key, DateOnly Month, string Name, decimal Quantity, decimal Dollars,
    decimal DollarQuantity);

/// <summary>A sales name that S-6 resolves to no code (and is not «Не товар»), summed over every month.</summary>
public sealed record UnresolvedName(string Key, string Name, decimal Quantity, decimal Dollars, int Months,
    DateOnly LastMonth);

/// <summary>
/// Everything the stock analysis reads, joined by code over one timeline (spec reports/003): stored movement and
/// sales months, a series per code, the dollars of all sales per month (resolved or not, for the store figures), the
/// sales names without a code and the code of every resolved sales name key.
/// </summary>
public sealed record StockData(
    StockTimeline Timeline,
    IReadOnlyList<StockMonthInfo> StockMonths,
    IReadOnlyList<SalesMonthInfo> SalesMonths,
    IReadOnlyDictionary<string, ProductSeries> Products,
    decimal[] AllDollars,
    IReadOnlyList<UnresolvedName> Unresolved,
    IReadOnlyDictionary<string, string> CodeByKey)
{
    public int ResolvedNames => CodeByKey.Count;

    /// <summary>The newest stored movement month, running or not.</summary>
    public StockMonthInfo? NewestStockMonth => StockMonths.Count == 0 ? null : StockMonths.MaxBy(month => month.Month);

    /// <summary>Whether the timeline month has a stored movement month.</summary>
    public bool HasMovement(int index) =>
        index >= 0 && index < Timeline.Count && StockMonths.Any(month => month.Month == Timeline[index]);
}
