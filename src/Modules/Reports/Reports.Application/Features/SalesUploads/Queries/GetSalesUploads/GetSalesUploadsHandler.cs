using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.SalesUploads.Queries.GetSalesUploads;

public sealed class GetSalesUploadsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesUploadsQuery, Result<IReadOnlyList<SalesUploadDto>>>
{
    public async ValueTask<Result<IReadOnlyList<SalesUploadDto>>> Handle(GetSalesUploadsQuery query,
        CancellationToken cancellationToken) =>
        Result.Success(await SalesUploadRows.ReadAsync(
            db.SalesUploads.OrderByDescending(upload => upload.CreatedAt).Take(GetSalesUploadsQuery.Limit),
            cancellationToken));
}
