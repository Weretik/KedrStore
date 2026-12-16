namespace Reports.Domain.SalesUploads;

/// <summary>
/// What a finished upload stored (R-13): the months of the file oldest first, how many lines, buyers and products they
/// had, how many product and buyer names still wait for a link (R-7), and the product rows that could not be read
/// (R-2): their count and the first of them.
/// </summary>
public readonly record struct SalesUploadResult(
    IReadOnlyList<SalesUploadMonth> Months,
    int Lines,
    int Buyers,
    int Products,
    int UnlinkedProducts,
    int UnlinkedBuyers,
    int SkippedRows,
    IReadOnlyList<string> SkippedExamples);

/// <summary>One stored month: whether it replaced an earlier upload and how many lines it has.</summary>
public readonly record struct SalesUploadMonth(DateOnly Month, DateOnly PeriodFrom, DateOnly PeriodTo, bool Replaced, int Lines);
