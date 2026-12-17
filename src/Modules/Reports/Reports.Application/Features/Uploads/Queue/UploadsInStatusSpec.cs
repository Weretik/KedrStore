namespace Reports.Application.Features.Uploads.Queue;

/// <summary>The uploads of one kind in one status, oldest first (the queue is taken in order).</summary>
public sealed class UploadsInStatusSpec<TUpload, TId, TResult> : Specification<TUpload>
    where TUpload : QueuedUpload<TId, TResult>
    where TResult : struct
{
    public UploadsInStatusSpec(UploadStatus status) =>
        Query.Where(upload => upload.Status == status).OrderBy(upload => upload.CreatedAt);
}
