using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.SiteModelDocuments.Shared;
using Catalog.Contracts.SiteModels;
using Catalog.Domain.Groups;

namespace Catalog.Application.Features.SiteModelDocuments.Queries.GetSiteModelDocuments;

public sealed class GetSiteModelDocumentsHandler(IReadCatalogDbContext db, SiteModelDocumentsReader reader)
    : IQueryHandler<GetSiteModelDocumentsQuery, Result<SiteModelDocumentsDto>>
{
    public async ValueTask<Result<SiteModelDocumentsDto>> Handle(GetSiteModelDocumentsQuery query,
        CancellationToken cancellationToken)
    {
        var modelId = ProductGroupId.Create(query.ModelId);
        return await db.ProductGroups.AsNoTracking().AnyAsync(model => model.Id == modelId, cancellationToken)
            ? Result.Success(await reader.ReadAsync(modelId, cancellationToken))
            : Result.NotFound();
    }
}
