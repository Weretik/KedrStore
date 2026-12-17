namespace Reports.Application.Features.Uploads.Messages;

/// <summary>
/// The background task «Обробка завантажень звітів» (reports/001 R-13, reports/003 S-2): sales and movement uploads.
/// The key stays the one the sales upload introduced; the Scheduling catalogue lists the same key and a test keeps the
/// two equal.
/// </summary>
public static class ReportUploadsTask
{
    public const string Key = "reports-sales-uploads";
}
