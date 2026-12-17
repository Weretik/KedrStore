using Reports.Application.Features.StockUploads.Shared;
using Reports.Application.Features.Uploads.Files;

namespace Reports.Application.Features.StockUploads.Commands.QueueStockUpload;

/// <summary>
/// S-2: keeps the «Рух товарів» file «в черзі» and asks for the background processing; the months are stored by the
/// task «Обробка завантажень звітів», not in this request.
/// </summary>
public sealed record QueueStockUploadCommand(ReportFileUpload File) : ICommand<Result<StockUploadDto>>;
