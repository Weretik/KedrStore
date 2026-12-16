namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>An uploaded report file as the API received it.</summary>
public sealed record SalesReportUpload(string FileName, long Length, Func<Stream> OpenReadStream);

/// <summary>
/// Stores one month of the 1C sales report; a month already stored is replaced (spec reports/001 R-1…R-4), and the
/// new names are linked with the Admin products and clients where the name matches (R-7).
/// </summary>
public sealed record UploadSalesMonthCommand(SalesReportUpload File) : ICommand<Result<UploadSalesMonthResponse>>;
