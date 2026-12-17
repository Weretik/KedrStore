using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Application.Features.StockUploads.Queries.GetStockUpload;

public sealed class GetStockUploadHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockUploadQuery, Result<StockUploadDto>>
{
    public async ValueTask<Result<StockUploadDto>> Handle(GetStockUploadQuery query, CancellationToken cancellationToken)
    {
        var id = StockUploadId.FromStorage(query.Id);
        var rows = await StockUploadRows.ReadAsync(db.StockUploads.Where(upload => upload.Id == id), cancellationToken);
        return rows.Count == 0 ? Result<StockUploadDto>.NotFound() : Result.Success(rows[0]);
    }
}
