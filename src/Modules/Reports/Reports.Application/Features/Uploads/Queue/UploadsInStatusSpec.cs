namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>The uploads in one status, oldest first (R-13: the queue is taken in order).</summary>
public sealed class SalesUploadsInStatusSpec : Specification<SalesUpload>
{
    public SalesUploadsInStatusSpec(SalesUploadStatus status) =>
        Query.Where(upload => upload.Status == status).OrderBy(upload => upload.CreatedAt);
}
