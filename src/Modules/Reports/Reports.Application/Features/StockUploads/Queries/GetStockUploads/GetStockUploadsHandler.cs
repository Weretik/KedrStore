using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Application.Features.StockUploads.Queries.GetStockUploads;

public sealed class GetStockUploadsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockUploadsQuery, Result<IReadOnlyList<StockUploadDto>>>
{
    public async ValueTask<Result<IReadOnlyList<StockUploadDto>>> Handle(GetStockUploadsQuery query,
        CancellationToken cancellationToken) =>
        Result.Success(await StockUploadRows.ReadAsync(
            db.StockUploads.OrderByDescending(upload => upload.CreatedAt).Take(StockUploadRows.Limit),
            cancellationToken));
}
