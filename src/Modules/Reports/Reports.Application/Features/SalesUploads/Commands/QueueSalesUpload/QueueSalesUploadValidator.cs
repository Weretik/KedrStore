using Reports.Application.Features.Uploads.Files;

namespace Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;

public sealed class QueueSalesUploadValidator : AbstractValidator<QueueSalesUploadCommand>
{
    public QueueSalesUploadValidator() => this.AddFileRules(x => x.File);
}
