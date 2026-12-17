namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6, R-15: the chosen month, the months «зазвичай» is made of (the other stored months, the nearest first, or the
/// same month last year), and the products or buyers that sag, sell over the norm, or are new or rare (only those
/// sold this month; at most <see cref="GetSalesDeviationsHandler.RareLimit"/>). <c>Measure</c> is «quantity» or
/// «turnover» (dollars only), <c>Subject</c> «products» or «buyers», <c>Base</c> «usual» or «lastYear».
/// </summary>
public sealed record SalesDeviationsDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsWholeMonth,
    IReadOnlyList<DateOnly> ComparedMonths,
    int Threshold,
    string Measure,
    string Subject,
    string Base,
    IReadOnlyList<DeviationRowDto> Sagging,
    IReadOnlyList<DeviationRowDto> OverNorm,
    IReadOnlyList<DeviationRowDto> Rare,
    int RareTotal);

/// <param name="Key">The name key of the product or buyer (lower case, single spaces).</param>
/// <param name="Code">The 1C code of the linked Admin product or client, or null.</param>
/// <param name="Currency">Only for turnover: always «USD»; quantity rows have none.</param>
/// <param name="MonthsSold">In how many of the compared months it sold.</param>
/// <param name="Usual">The median of the compared months (R-23); <c>Mean</c> is their average.</param>
/// <param name="StockOut">R-22: products only; the stock started or ended the chosen month at zero.</param>
public sealed record DeviationRowDto(
    string Key,
    string Name,
    string? Code,
    string? Currency,
    decimal Usual,
    decimal Current,
    decimal Difference,
    decimal? DifferencePercent,
    int MonthsSold,
    bool StockOut,
    decimal Mean);
