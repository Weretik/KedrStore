using BuildingBlocks.Infrastructure.Persistence;
using Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Documents;

namespace Catalog.Infrastructure.Persistence.Groups.Documents;

internal sealed class ProductGroupDocumentListStore(CatalogDbContext db) : IProductGroupDocumentListStore
{
    public Task<ProductGroupDocumentList?> FindAsync(ProductGroupId modelId, CancellationToken cancellationToken)
        => db.ProductGroupDocumentLists.Include(list => list.Documents)
            .FirstOrDefaultAsync(list => list.GroupId == modelId, cancellationToken);

    public async Task<bool> TrySaveAsync(ProductGroupDocumentList list, CancellationToken cancellationToken)
    {
        if (db.Entry(list).State == EntityState.Detached)
            db.ProductGroupDocumentLists.Add(list);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException error) when (UniqueViolation.Is(error))
        {
            return false;
        }
    }
}
