using BuildingBlocks.Application.Caching;
using Catalog.Application.Features.SiteModels.Shared.State;
using Catalog.Contracts.Products.SiteVisibility;

namespace Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;

/// <summary>
/// A person chooses «Показувати на сайті» for one product: as 1C, yes or no. The choice wins over 1C and the sync keeps
/// it (spec catalog/014 SV-04).
/// </summary>
public sealed record SetProductSiteVisibilityCommand(int ProductId, SetProductSiteVisibilityRequest Request)
    : ICommand<Result<ProductSiteVisibilityDto>>, IInvalidatesReadCache
{
    public IReadOnlyCollection<string> InvalidatedCacheTags => [SiteModelStateReader.Tag];
}
