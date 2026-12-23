using System.Globalization;
using BuildingBlocks.Application.Caching;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.SiteModels.Shared.State;
using Catalog.Domain.Groups.Texts;

namespace Catalog.Application.Features.SiteModels.Shared;

/// <summary>
/// Keeps the pictures of model descriptions in step with the media library: a replaced file gets its new address, a
/// deleted one leaves the text. Called by the Media change listener after the library saved its change; a repeat
/// changes nothing.
/// </summary>
public sealed class SiteModelDescriptionPictures(
    IReadCatalogDbContext db,
    ICatalogRepository<ProductGroupText> texts,
    ISiteModelDescriptionCleaner cleaner,
    IReadCache cache,
    TimeProvider clock)
{
    public async Task RefreshAsync(long fileId, CancellationToken cancellationToken)
    {
        var link = string.Create(CultureInfo.InvariantCulture,
            $"{ISiteModelDescriptionCleaner.PictureFileIdAttribute}=\"{fileId}\"");
        var linked = await db.ProductGroupTexts.Where(text => text.DescriptionHtml.Contains(link))
            .ToListAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var changed = false;
        foreach (var text in linked)
        {
            var clean = await cleaner.CleanAsync(text.DescriptionHtml, cancellationToken);
            var description = ProductGroupDescription.Create(clean.Html, clean.Text);
            changed |= description.IsSuccess && text.ChangeDescription(description.Value, now);
        }

        if (!changed)
            return;

        await texts.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(SiteModelStateReader.Tag, cancellationToken);
    }
}
