using Reports.Application.Features.SalesUploads.Shared;
using Reports.Application.Features.Uploads.Messages;

namespace Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;

/// <summary>
/// R-13: checks that the file is an .xlsx (a zip), stores it as an upload «в черзі» and, in the same save, the outbox
/// message that starts the background task. A repeat stores a second upload, which replaces the same months again.
/// </summary>
public sealed class QueueSalesUploadHandler(
    IReportsRepository<SalesUpload> uploads,
    IReportsOutbox outbox,
    TimeProvider clock)
    : ICommandHandler<QueueSalesUploadCommand, Result<SalesUploadDto>>
{
    public async ValueTask<Result<SalesUploadDto>> Handle(QueueSalesUploadCommand command,
        CancellationToken cancellationToken)
    {
        var content = await command.File.ReadExcelAsync(cancellationToken);
        if (!content.IsSuccess)
            return Result<SalesUploadDto>.Invalid(content.ValidationErrors.ToArray());

        var created = SalesUpload.Create(command.File.FileName, content.Value, clock.GetUtcNow());
        if (created.IsFailure)
            return created.Error!.ToResult<SalesUploadDto>();

        await uploads.AddAsync(created.Value, cancellationToken);
        outbox.Add(new SalesUploadQueued(created.Value.Id.Value));
        await uploads.SaveChangesAsync(cancellationToken);
        return Result.Success(SalesUploadRows.ToDto(created.Value));
    }
}
