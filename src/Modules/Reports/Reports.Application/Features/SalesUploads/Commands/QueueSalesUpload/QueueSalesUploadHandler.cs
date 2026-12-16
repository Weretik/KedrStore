using Reports.Application.Features.SalesUploads.Messages;
using Reports.Application.Features.SalesUploads.Shared;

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
    public const string NotExcelMessage = "Файл має бути Excel (.xlsx). Збережіть таблицю як .xlsx і спробуйте ще раз.";
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    public async ValueTask<Result<SalesUploadDto>> Handle(QueueSalesUploadCommand command,
        CancellationToken cancellationToken)
    {
        byte[] content;
        await using (var stream = command.File.OpenReadStream())
        using (var copy = new MemoryStream())
        {
            await stream.CopyToAsync(copy, cancellationToken);
            content = copy.ToArray();
        }

        if (!content.AsSpan().StartsWith(ZipSignature))
            return Result<SalesUploadDto>.Invalid(new ValidationError(SalesMonthErrors.FileField, NotExcelMessage, null,
                ValidationSeverity.Error));

        var created = SalesUpload.Create(command.File.FileName, content, command.Source, clock.GetUtcNow());
        if (created.IsFailure)
            return created.Error!.ToResult<SalesUploadDto>();

        await uploads.AddAsync(created.Value, cancellationToken);
        outbox.Add(new SalesUploadQueued(created.Value.Id.Value));
        await uploads.SaveChangesAsync(cancellationToken);
        return Result.Success(SalesUploadRows.ToDto(created.Value));
    }
}
