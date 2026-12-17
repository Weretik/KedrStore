using Reports.Application.Features.Uploads.Files;

namespace Reports.Application.Features.StockUploads.Commands.QueueStockUpload;

public sealed class QueueStockUploadValidator : AbstractValidator<QueueStockUploadCommand>
{
    public QueueStockUploadValidator() => this.AddFileRules(x => x.File);
}
