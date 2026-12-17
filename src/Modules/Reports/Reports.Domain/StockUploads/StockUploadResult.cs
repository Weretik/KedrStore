namespace Reports.Domain.StockUploads;

/// <summary>
/// What a finished movement upload stored (S-3): the months oldest first, rows and codes, codes no earlier stored month
/// had, rows that could not be read and rows with a negative quantity (their count and the first of them).
/// </summary>
public readonly record struct StockUploadResult(
    IReadOnlyList<StockUploadMonth> Months,
    int Rows,
    int Codes,
    int NewCodes,
    int SkippedRows,
    IReadOnlyList<string> SkippedExamples,
    int NegativeRows,
    IReadOnlyList<string> NegativeExamples);

/// <summary>One stored month: its period, whether it is running, whether it replaced an earlier upload, and its size.</summary>
public readonly record struct StockUploadMonth(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsPartial,
    bool Replaced,
    int Rows,
    int NegativeRows);
