namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviationItem;

/// <summary>
/// R-16: one product or buyer for the panel «Графік». <c>Usual</c>, <c>Current</c> and <c>Difference</c> are the same
/// as its row of the deviation report; <c>UsualWholeMonth</c> is «зазвичай» for a whole month, the line over the bars.
/// <c>Usual</c> is the median of the compared months (R-23); <c>Mean</c> and <c>MeanWholeMonth</c> are their average.
/// <c>Parts</c> are the buyers of a product or the products of a buyer, the biggest change first, at most
/// <see cref="GetSalesDeviationItemHandler.PartsLimit"/>; the rest is summed in <c>OthersCount</c> and
/// <c>OthersDifference</c>.
/// </summary>
public sealed record SalesDeviationItemDto(
    string Key,
    string Name,
    string? Code,
    string Subject,
    string Measure,
    string Base,
    DateOnly Month,
    bool IsWholeMonth,
    decimal Usual,
    decimal Current,
    decimal Difference,
    decimal? DifferencePercent,
    decimal UsualWholeMonth,
    IReadOnlyList<ItemMonthDto> Months,
    IReadOnlyList<ItemPartDto> Parts,
    int OthersCount,
    decimal OthersDifference,
    decimal Mean,
    decimal MeanWholeMonth);

/// <param name="Amount">As stored for the month's period.</param>
/// <param name="WholeMonthAmount">Scaled to the whole month (equal for a whole month).</param>
public sealed record ItemMonthDto(DateOnly Month, decimal Amount, decimal WholeMonthAmount, bool IsWholeMonth);

public sealed record ItemPartDto(string Key, string Name, decimal Usual, decimal Current, decimal Difference);
