using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;

public sealed class GetSalesUploadHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesUploadQuery, Result<SalesUploadDto>>
{
    public async ValueTask<Result<SalesUploadDto>> Handle(GetSalesUploadQuery query, CancellationToken cancellationToken)
    {
        var id = SalesUploadId.FromStorage(query.Id);
        var rows = await SalesUploadRows.ReadAsync(db.SalesUploads.Where(upload => upload.Id == id), cancellationToken);
        return rows.Count == 0 ? Result<SalesUploadDto>.NotFound() : Result.Success(rows[0]);
    }
}
