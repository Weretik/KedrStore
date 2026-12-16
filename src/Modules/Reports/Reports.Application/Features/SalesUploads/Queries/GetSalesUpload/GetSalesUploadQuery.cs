using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;

/// <summary>R-13: one upload by its id, for the admin page and the script.</summary>
public sealed record GetSalesUploadQuery(Guid Id) : IQuery<Result<SalesUploadDto>>;
