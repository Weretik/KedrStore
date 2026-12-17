namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <param name="IsWholeMonth">False for a part of the month, such as 1–16 December.</param>
/// <param name="UploadedAt">When the month's file was last uploaded.</param>
/// <param name="Buyers">Distinct buyers of the month.</param>
/// <param name="Quantity">Pieces sold in the month, every line.</param>
/// <param name="Dollars">USD turnover of the month; UAH lines are not added.</param>
/// <param name="NamesWithoutCode">Product names of the month without a 1C code (reports/003 S-6), not «Не товар».</param>
public sealed record SalesMonthDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsWholeMonth,
    string SourceName,
    DateTimeOffset UploadedAt,
    int Lines,
    int Buyers,
    decimal Quantity,
    decimal Dollars,
    int NamesWithoutCode);
