using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.SalesUploads.Queries.GetSalesUploads;

/// <summary>R-13: the last <see cref="Limit"/> uploads, newest first, for the admin page.</summary>
public sealed record GetSalesUploadsQuery : IQuery<Result<IReadOnlyList<SalesUploadDto>>>
{
    public const int Limit = 20;
}
