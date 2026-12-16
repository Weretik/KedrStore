namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>
/// The months stored from the file (a tab per month), oldest first, how many lines, buyers and products they had, and
/// how many of their product and buyer names still wait for a link (R-7).
/// </summary>
public sealed record UploadSalesMonthResponse(
    IReadOnlyList<UploadedSalesMonth> Months,
    int Lines,
    int Buyers,
    int Products,
    int UnlinkedProducts,
    int UnlinkedBuyers);

/// <summary>One stored month: whether it replaced an earlier upload and how many lines it has.</summary>
public sealed record UploadedSalesMonth(DateOnly Month, DateOnly PeriodFrom, DateOnly PeriodTo, bool Replaced, int Lines);
