using Catalog.Application.Abstractions.Media;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.SiteModels;
using Catalog.Domain.Groups;

namespace Catalog.Application.Features.SiteModelDocuments.Shared;

/// <summary>Reads the model's documents as the admin shows them; a document whose file is gone is left out.</summary>
public sealed class SiteModelDocumentsReader(IReadCatalogDbContext db, IModelDocumentFiles files)
{
    public async Task<SiteModelDocumentsDto> ReadAsync(ProductGroupId modelId, CancellationToken cancellationToken)
    {
        var version = await db.ProductGroupDocumentLists.AsNoTracking()
            .Where(list => list.GroupId == modelId).Select(list => list.Version)
            .FirstOrDefaultAsync(cancellationToken);
        var documents = await db.ProductGroupDocuments.AsNoTracking()
            .Where(document => document.GroupId == modelId).OrderBy(document => document.Position)
            .ToListAsync(cancellationToken);
        var stored = await files.GetAsync(documents.Select(document => document.FileId.Value).ToList(),
            cancellationToken);

        return new SiteModelDocumentsDto(version, documents
            .Where(document => stored.ContainsKey(document.FileId.Value))
            .Select(document => (Document: document, File: stored[document.FileId.Value]))
            .Select(row => new SiteModelDocumentDto(row.Document.Id.Value, row.File.Id, row.Document.TitleUk,
                row.Document.TitleRu, row.File.FileName, row.File.SizeBytes, row.File.Url))
            .ToList());
    }
}
