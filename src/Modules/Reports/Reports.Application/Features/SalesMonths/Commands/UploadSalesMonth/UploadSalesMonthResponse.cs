namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>
/// The stored month: whether it replaced an earlier upload, how many lines, buyers and products the file had, and how
/// many of its product and buyer names still wait for a link (R-7).
/// </summary>
public sealed record UploadSalesMonthResponse(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool Replaced,
    int Lines,
    int Buyers,
    int Products,
    int UnlinkedProducts,
    int UnlinkedBuyers);
