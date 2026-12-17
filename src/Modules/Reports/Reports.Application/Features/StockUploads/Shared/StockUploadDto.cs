namespace Reports.Application.Features.StockUploads.Shared;

/// <summary>
/// S-2: one movement upload as the admin page sees it. <see cref="Result"/> is set when it is «готово»,
/// <see cref="Error"/> when it is «помилка». <see cref="Status"/> is queued, processing, done or failed.
/// </summary>
public sealed record StockUploadDto(
    Guid Id,
    string FileName,
    long Size,
    string Status,
    int Attempts,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    string? Error,
    StockUploadResultDto? Result);

/// <summary>S-3: what a finished upload stored.</summary>
public sealed record StockUploadResultDto(
    IReadOnlyList<UploadedStockMonthDto> Months,
    int Rows,
    int Codes,
    int NewCodes,
    int SkippedRows,
    IReadOnlyList<string> SkippedExamples,
    int NegativeRows,
    IReadOnlyList<string> NegativeExamples);

/// <summary>One stored month of the upload.</summary>
public sealed record UploadedStockMonthDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsPartial,
    bool Replaced,
    int Rows,
    int NegativeRows);
