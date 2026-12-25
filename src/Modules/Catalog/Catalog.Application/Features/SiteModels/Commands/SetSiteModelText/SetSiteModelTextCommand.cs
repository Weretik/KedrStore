using BuildingBlocks.Application.Caching;
using Catalog.Application.Features.SiteModels.Shared.State;
using Catalog.Contracts.SiteModels;

namespace Catalog.Application.Features.SiteModels.Commands.SetSiteModelText;

/// <param name="CanEditSeo">Whether the user may change the SEO title and description (spec identity/004 R-4).</param>
public sealed record SetSiteModelTextCommand(int ModelId, string Language, SetSiteModelTextRequest Request, bool CanEditSeo)
    : ICommand<Result<SiteModelDto>>, IInvalidatesReadCache
{
    public IReadOnlyCollection<string> InvalidatedCacheTags => [SiteModelStateReader.Tag];
}
