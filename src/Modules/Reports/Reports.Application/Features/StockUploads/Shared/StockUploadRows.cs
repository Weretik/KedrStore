using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.StockUploads.Shared;

/// <summary>Reads movement uploads without their file and maps them to <see cref="StockUploadDto"/>.</summary>
public static class StockUploadRows
{
    public const int Limit = 20;

    /// <summary>Every column but the file content; the result is mapped after the query.</summary>
    public static async Task<IReadOnlyList<StockUploadDto>> ReadAsync(IQueryable<StockUpload> query,
        CancellationToken cancellationToken)
    {
        var rows = await query.AsNoTracking()
            .Select(upload => new
            {
                upload.Id,
                upload.FileName,
                upload.Size,
                upload.Status,
                upload.Attempts,
                upload.CreatedAt,
                upload.StartedAt,
                upload.FinishedAt,
                upload.Error,
                upload.Result,
            })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new StockUploadDto(row.Id.Value, row.FileName, row.Size,
                SalesUploadRows.Name(row.Status), row.Attempts, row.CreatedAt, row.StartedAt, row.FinishedAt, row.Error,
                ToDto(row.Result)))
            .ToList();
    }

    public static StockUploadDto ToDto(StockUpload upload) =>
        new(upload.Id.Value, upload.FileName, upload.Size, SalesUploadRows.Name(upload.Status), upload.Attempts,
            upload.CreatedAt, upload.StartedAt, upload.FinishedAt, upload.Error, ToDto(upload.Result));

    private static StockUploadResultDto? ToDto(StockUploadResult? result) =>
        result is not { } value
            ? null
            : new StockUploadResultDto(
                value.Months.Select(month => new UploadedStockMonthDto(month.Month, month.PeriodFrom, month.PeriodTo,
                    month.IsPartial, month.Replaced, month.Rows, month.NegativeRows)).ToList(),
                value.Rows, value.Codes, value.NewCodes, value.SkippedRows, value.SkippedExamples, value.NegativeRows,
                value.NegativeExamples);
}
