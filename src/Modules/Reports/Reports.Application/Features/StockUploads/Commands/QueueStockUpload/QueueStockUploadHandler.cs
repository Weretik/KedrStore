using Reports.Application.Features.StockUploads.Shared;
using Reports.Application.Features.Uploads.Messages;

namespace Reports.Application.Features.StockUploads.Commands.QueueStockUpload;

/// <summary>
/// S-2: checks that the file is an .xlsx (a zip), stores it as a movement upload «в черзі» and, in the same save, the
/// outbox message that starts the background task. A repeat stores a second upload, which replaces the same months.
/// </summary>
public sealed class QueueStockUploadHandler(
    IReportsRepository<StockUpload> uploads,
    IReportsOutbox outbox,
    TimeProvider clock)
    : ICommandHandler<QueueStockUploadCommand, Result<StockUploadDto>>
{
    public async ValueTask<Result<StockUploadDto>> Handle(QueueStockUploadCommand command,
        CancellationToken cancellationToken)
    {
        var content = await command.File.ReadExcelAsync(cancellationToken);
        if (!content.IsSuccess)
            return Result<StockUploadDto>.Invalid(content.ValidationErrors.ToArray());

        var created = StockUpload.Create(command.File.FileName, content.Value, clock.GetUtcNow());
        if (created.IsFailure)
            return created.Error!.ToResult<StockUploadDto>();

        await uploads.AddAsync(created.Value, cancellationToken);
        outbox.Add(new StockUploadQueued(created.Value.Id.Value));
        await uploads.SaveChangesAsync(cancellationToken);
        return Result.Success(StockUploadRows.ToDto(created.Value));
    }
}
