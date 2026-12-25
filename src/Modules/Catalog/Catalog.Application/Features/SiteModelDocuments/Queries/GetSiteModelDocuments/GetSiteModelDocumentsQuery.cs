using Catalog.Contracts.SiteModels;

namespace Catalog.Application.Features.SiteModelDocuments.Queries.GetSiteModelDocuments;

public sealed record GetSiteModelDocumentsQuery(int ModelId) : IQuery<Result<SiteModelDocumentsDto>>;
