using Reports.Domain.Uploads;

namespace Reports.Domain.SalesUploads;

/// <summary>
/// R-13: a sales report file in the background processing queue; the state machine is <see cref="QueuedUpload{TId,TResult}"/>.
/// </summary>
public sealed class SalesUpload : QueuedUpload<SalesUploadId, SalesUploadResult>, IAggregateRoot
{
    private SalesUpload() { }

    public static DomainResult<SalesUpload> Create(string fileName, byte[] content, DateTimeOffset now)
    {
        var name = CheckFile(fileName, content);
        if (name.IsFailure)
            return name.Error!;
        var upload = new SalesUpload();
        upload.Queue(SalesUploadId.New(now), name.Value, content, now);
        return upload;
    }
}
