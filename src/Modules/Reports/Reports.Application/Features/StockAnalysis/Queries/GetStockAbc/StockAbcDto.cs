namespace Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

/// <param name="SeriesMonths">The 24 months of each row's <c>sold</c>, oldest first.</param>
/// <param name="TotalDollars">The dollars of every classified code over the 12 months up to <c>M</c>.</param>
/// <param name="Matrix">Nine cells, A–C × even, jumps, rare.</param>
public sealed record StockAbcDto(
    DateOnly Month,
    IReadOnlyList<DateOnly> SeriesMonths,
    decimal TotalDollars,
    IReadOnlyList<AbcCellDto> Matrix,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<StockAbcRowDto> Rows);

/// <param name="Class">`A`, `B` or `C`.</param>
/// <param name="Stability">`even`, `jumps` or `rare`.</param>
/// <param name="Share">Percent of <c>totalDollars</c>.</param>
public sealed record AbcCellDto(string Class, string Stability, int Count, decimal Dollars, decimal Share);

/// <param name="ToOrder">«Під замовлення» (S-11).</param>
public sealed record StockAbcRowDto(
    string Code,
    string Name,
    string? Group,
    string Class,
    string Stability,
    decimal Dollars,
    decimal AveragePerMonth,
    decimal Stock,
    bool ToOrder,
    IReadOnlyList<decimal> Sold,
    decimal MedianPerMonth);
