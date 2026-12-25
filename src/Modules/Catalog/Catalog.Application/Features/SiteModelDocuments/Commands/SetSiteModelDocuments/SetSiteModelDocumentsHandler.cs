using Catalog.Application.Abstractions.Media;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.SiteModelDocuments.Shared;
using Catalog.Contracts.SiteModels;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Documents;
using Microsoft.Extensions.Logging;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;

/// <summary>
/// Saves the model's documents: titles, order, added, replaced and removed files (spec catalog/016). The files no
/// document names any more are deleted after the save.
/// </summary>
public sealed class SetSiteModelDocumentsHandler(
    IReadCatalogDbContext db,
    IProductGroupDocumentListStore lists,
    IModelDocumentFiles files,
    SiteModelDocumentsReader reader,
    TimeProvider clock,
    ILogger<SetSiteModelDocumentsHandler> logger)
    : ICommandHandler<SetSiteModelDocumentsCommand, Result<SiteModelDocumentsDto>>
{
    public async ValueTask<Result<SiteModelDocumentsDto>> Handle(SetSiteModelDocumentsCommand command,
        CancellationToken cancellationToken)
    {
        var modelId = ProductGroupId.Create(command.ModelId);
        var status = await db.ProductGroups.AsNoTracking().Where(model => model.Id == modelId)
            .Select(model => (ProductGroupStatus?)model.Status).FirstOrDefaultAsync(cancellationToken);
        if (status is null)
            return Result.NotFound();
        // Automation may still remove a proposal, and its files would be left without an owner.
        if (status != ProductGroupStatus.Accepted)
            return Result<SiteModelDocumentsDto>.Conflict("Спершу погодьте модель, потім додавайте документи.");

        var now = clock.GetUtcNow();
        var existing = await lists.FindAsync(modelId, cancellationToken);
        if (RowVersions.IsStale(command.Request.Version, existing?.Version ?? 0))
            return RowVersions.Changed<SiteModelDocumentsDto>();

        var list = existing ?? ProductGroupDocumentList.Create(modelId, now);
        var before = list.Documents.Select(document => document.FileId).ToHashSet();
        var entries = new List<ProductGroupDocumentEntry>();
        foreach (var item in command.Request.Items)
        {
            var title = ProductGroupDocumentTitle.Create(item.TitleUk, item.TitleRu);
            if (title.IsFailure)
                return title.Error!.ToResult<SiteModelDocumentsDto>();
            entries.Add(new ProductGroupDocumentEntry(
                item.Id is { } id ? ProductGroupDocumentId.Create(id) : null, MediaFileId.Create(item.FileId),
                title.Value));
        }

        var added = entries.Select(entry => entry.FileId).Where(file => !before.Contains(file)).ToList();
        if (!await AreFreeAsync(added, cancellationToken))
            return Result<SiteModelDocumentsDto>.Invalid(new ValidationError("items",
                "Файл не знайдено. Завантажте його ще раз.", null, ValidationSeverity.Error));

        var replaced = list.Replace(entries, now);
        if (replaced.IsFailure)
            return replaced.Error!.ToResult<SiteModelDocumentsDto>();
        if (replaced.Value)
        {
            if (!await lists.TrySaveAsync(list, cancellationToken))
                return RowVersions.Changed<SiteModelDocumentsDto>();
            await DeleteFilesAsync(before.Except(entries.Select(entry => entry.FileId)).ToList());
        }

        return Result.Success(await reader.ReadAsync(modelId, cancellationToken));
    }

    /// <summary>Uploaded as model documents and not used by another document.</summary>
    private async Task<bool> AreFreeAsync(List<MediaFileId> added, CancellationToken cancellationToken)
    {
        if (added.Count == 0)
            return true;
        var stored = await files.GetAsync(added.Select(file => file.Value).ToList(), cancellationToken);
        return added.TrueForAll(file => stored.ContainsKey(file.Value))
               && !await db.ProductGroupDocuments.AnyAsync(document => added.Contains(document.FileId),
                   cancellationToken);
    }

    /// <summary>The list is already saved, so a CDN failure is logged and does not fail the save.</summary>
    private async Task DeleteFilesAsync(List<MediaFileId> removed)
    {
        var ids = removed.Select(file => file.Value).ToList();
        try
        {
            await files.DeleteAsync(ids, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Files {MediaFileIds} of removed model documents were not deleted", ids);
        }
    }
}
