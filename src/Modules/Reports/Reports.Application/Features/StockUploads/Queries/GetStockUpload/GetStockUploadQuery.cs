using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Application.Features.StockUploads.Queries.GetStockUpload;

/// <summary>S-2: one movement upload by its id, for the admin page's polling.</summary>
public sealed record GetStockUploadQuery(Guid Id) : IQuery<Result<StockUploadDto>>;
