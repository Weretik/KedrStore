using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Application.Features.StockUploads.Queries.GetStockUploads;

/// <summary>S-2: the last 20 movement uploads, newest first, for the admin page.</summary>
public sealed record GetStockUploadsQuery : IQuery<Result<IReadOnlyList<StockUploadDto>>>;
