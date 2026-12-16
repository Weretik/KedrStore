using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;

/// <summary>An uploaded report file as the API received it.</summary>
public sealed record SalesReportUpload(string FileName, long Length, Func<Stream> OpenReadStream);

/// <summary>
/// R-13: keeps the 1C sales report file «в черзі» and asks for the background processing; the months are stored by
/// the task «Обробка завантажень продажів», not in this request.
/// </summary>
public sealed record QueueSalesUploadCommand(SalesReportUpload File, SalesUploadSource Source)
    : ICommand<Result<SalesUploadDto>>;
