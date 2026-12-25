using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.SiteModels.Shared;
using Catalog.Contracts.SiteModels;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Texts;

namespace Catalog.Application.Features.SiteModels.Commands.SetSiteModelText;

/// <summary>Saves the description and SEO texts of one language; the description is sanitized first (R-07).</summary>
public sealed class SetSiteModelTextHandler(
    IReadCatalogDbContext db,
    ICatalogRepository<ProductGroupText> texts,
    SiteModelReader reader,
    ISiteModelDescriptionCleaner cleaner,
    TimeProvider clock)
    : ICommandHandler<SetSiteModelTextCommand, Result<SiteModelDto>>
{
    public async ValueTask<Result<SiteModelDto>> Handle(SetSiteModelTextCommand command,
        CancellationToken cancellationToken)
    {
        var modelId = ProductGroupId.Create(command.ModelId);
        if (!await db.ProductGroups.AnyAsync(group => group.Id == modelId, cancellationToken))
            return Result.NotFound();

        var now = clock.GetUtcNow();
        var request = command.Request;
        var clean = await cleaner.CleanAsync(
            request.DescriptionHtml ?? PlainDescription.ToHtml(request.Description), cancellationToken);
        var description = ProductGroupDescription.Create(clean.Html, clean.Text);
        if (description.IsFailure)
            return description.Error!.ToResult<SiteModelDto>();

        var text = await db.ProductGroupTexts
            .SingleOrDefaultAsync(row => row.GroupId == modelId && row.Language == command.Language, cancellationToken);
        if (RowVersions.IsStale(request.Version, text?.Version ?? 0))
            return RowVersions.Changed<SiteModelDto>();
        var isNew = text is null;
        text ??= ProductGroupText.Create(modelId, command.Language, now);
        if (!command.CanEditSeo && text.ChangesSeo(request.SeoTitle, request.SeoDescription))
            return ProductGroupErrors.SeoNotAllowed().ToResult<SiteModelDto>();
        var updated = text.Update(request.ShortDescription, description.Value, request.SeoTitle,
            request.SeoDescription, now);
        if (updated.IsFailure)
            return updated.Error!.ToResult<SiteModelDto>();

        if (isNew)
            await texts.AddAsync(text, cancellationToken);
        if (isNew || updated.Value)
            await texts.SaveChangesAsync(cancellationToken);

        return Result.Success((await reader.ReadAsync(command.ModelId, cancellationToken))!);
    }
}
