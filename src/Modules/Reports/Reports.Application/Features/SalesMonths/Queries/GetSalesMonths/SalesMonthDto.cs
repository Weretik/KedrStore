namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <param name="IsWholeMonth">False for a part of the month, such as 1–16 December.</param>
/// <param name="UploadedAt">When the month's file was last uploaded.</param>
public sealed record SalesMonthDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsWholeMonth,
    string SourceName,
    DateTimeOffset UploadedAt,
    int Lines);
