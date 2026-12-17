using Reports.Application.Features.SalesUploads.Shared;
using Reports.Application.Features.Uploads.Files;

namespace Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;

/// <summary>
/// R-13: keeps the 1C sales report file «в черзі» and asks for the background processing; the months are stored by
/// the task «Обробка завантажень звітів», not in this request.
/// </summary>
public sealed record QueueSalesUploadCommand(ReportFileUpload File)
    : ICommand<Result<SalesUploadDto>>;
