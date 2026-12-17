using Reports.Domain.Uploads;

namespace Reports.Domain.StockUploads;

/// <summary>
/// S-2: a «Рух товарів» file in the background processing queue; the state machine is
/// <see cref="QueuedUpload{TId,TResult}"/>, shared with the sales upload.
/// </summary>
public sealed class StockUpload : QueuedUpload<StockUploadId, StockUploadResult>, IAggregateRoot
{
    private StockUpload() { }

    public static DomainResult<StockUpload> Create(string fileName, byte[] content, DateTimeOffset now)
    {
        var name = CheckFile(fileName, content);
        if (name.IsFailure)
            return name.Error!;
        var upload = new StockUpload();
        upload.Queue(StockUploadId.New(now), name.Value, content, now);
        return upload;
    }
}
