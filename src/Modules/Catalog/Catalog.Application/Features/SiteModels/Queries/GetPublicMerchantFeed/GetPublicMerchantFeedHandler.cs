using Catalog.Application.Features.SiteModels.Shared.Public;
using Catalog.Application.Shared;
using Catalog.Contracts.SiteModels.Public;

namespace Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;

/// <summary>The feed items from the shared public catalogue (spec catalog/013 R-04): no query per product.</summary>
public sealed class GetPublicMerchantFeedHandler(PublicModelCatalogReader reader)
    : IQueryHandler<GetPublicMerchantFeedQuery, Result<PublicMerchantFeedDto>>
{
    public async ValueTask<Result<PublicMerchantFeedDto>> Handle(GetPublicMerchantFeedQuery query,
        CancellationToken cancellationToken)
    {
        var catalog = await reader.ReadAsync(cancellationToken);
        return Result.Success(new PublicMerchantFeedDto(
            MerchantFeedItems.Build(catalog, CatalogLanguage.Normalize(query.Lang))));
    }
}
