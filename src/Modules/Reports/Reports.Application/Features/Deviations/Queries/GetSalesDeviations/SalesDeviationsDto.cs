namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6: the chosen month, the other months «зазвичай» is made of (the nearest, before or after it), and the products that sag, sell over the norm,
/// or are new or rare (only those sold this month; at most <see cref="GetSalesDeviationsHandler.RareLimit"/>).
/// <c>Measure</c> is «quantity» or «turnover».
/// </summary>
public sealed record SalesDeviationsDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsWholeMonth,
    IReadOnlyList<DateOnly> ComparedMonths,
    int Threshold,
    string Measure,
    IReadOnlyList<DeviationRowDto> Sagging,
    IReadOnlyList<DeviationRowDto> OverNorm,
    IReadOnlyList<DeviationRowDto> Rare,
    int RareTotal);

/// <param name="Currency">Only for turnover: the currency of the row; quantity rows have none.</param>
/// <param name="ProductCode">The 1C code of the linked Admin product, or null.</param>
/// <param name="MonthsSold">In how many of the compared months the product sold.</param>
public sealed record DeviationRowDto(
    string ProductKey,
    string ProductName,
    string? ProductCode,
    string? Currency,
    decimal Usual,
    decimal Current,
    decimal Difference,
    decimal? DifferencePercent,
    int MonthsSold);
