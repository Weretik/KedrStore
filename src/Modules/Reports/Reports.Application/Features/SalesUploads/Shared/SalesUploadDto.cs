namespace Reports.Application.Features.SalesUploads.Shared;

/// <summary>
/// R-13: one sales upload as the admin page and the script see it. <see cref="Result"/> is set when it is «готово»,
/// <see cref="Error"/> when it is «помилка». <see cref="Status"/> is queued, processing, done or failed;
/// <see cref="Source"/> is admin or key.
/// </summary>
public sealed record SalesUploadDto(
    Guid Id,
    string FileName,
    long Size,
    string Source,
    string Status,
    int Attempts,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    string? Error,
    SalesUploadResultDto? Result);

/// <summary>What a finished upload stored (R-1, R-2, R-4, R-7).</summary>
public sealed record SalesUploadResultDto(
    IReadOnlyList<UploadedSalesMonthDto> Months,
    int Lines,
    int Buyers,
    int Products,
    int UnlinkedProducts,
    int UnlinkedBuyers,
    int SkippedRows,
    IReadOnlyList<string> SkippedExamples);

/// <summary>One stored month: whether it replaced an earlier upload and how many lines it has.</summary>
public sealed record UploadedSalesMonthDto(DateOnly Month, DateOnly PeriodFrom, DateOnly PeriodTo, bool Replaced, int Lines);
