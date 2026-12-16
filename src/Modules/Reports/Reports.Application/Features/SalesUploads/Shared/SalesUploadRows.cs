using System.Text.Json;

namespace Reports.Application.Features.SalesUploads.Shared;

/// <summary>Reads uploads without their file and maps them to <see cref="SalesUploadDto"/>.</summary>
public static class SalesUploadRows
{
    /// <summary>Every column but the file content; the result is mapped after the query.</summary>
    public static async Task<IReadOnlyList<SalesUploadDto>> ReadAsync(IQueryable<SalesUpload> query,
        CancellationToken cancellationToken)
    {
        var rows = await query.AsNoTracking()
            .Select(upload => new
            {
                upload.Id,
                upload.FileName,
                upload.Size,
                upload.Source,
                upload.Status,
                upload.Attempts,
                upload.CreatedAt,
                upload.StartedAt,
                upload.FinishedAt,
                upload.Error,
                upload.Result,
            })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new SalesUploadDto(row.Id.Value, row.FileName, row.Size, Name(row.Source), Name(row.Status),
                row.Attempts, row.CreatedAt, row.StartedAt, row.FinishedAt, row.Error, ToDto(row.Result)))
            .ToList();
    }

    public static SalesUploadDto ToDto(SalesUpload upload) =>
        new(upload.Id.Value, upload.FileName, upload.Size, Name(upload.Source), Name(upload.Status), upload.Attempts,
            upload.CreatedAt, upload.StartedAt, upload.FinishedAt, upload.Error, ToDto(upload.Result));

    /// <summary>The JSON name of a status or source: «Queued» is «queued».</summary>
    public static string Name<TEnum>(TEnum value) where TEnum : struct, Enum =>
        JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    private static SalesUploadResultDto? ToDto(SalesUploadResult? result) =>
        result is not { } value
            ? null
            : new SalesUploadResultDto(
                value.Months.Select(month => new UploadedSalesMonthDto(month.Month, month.PeriodFrom, month.PeriodTo,
                    month.Replaced, month.Lines)).ToList(),
                value.Lines, value.Buyers, value.Products, value.UnlinkedProducts, value.UnlinkedBuyers,
                value.SkippedRows, value.SkippedExamples);
}
