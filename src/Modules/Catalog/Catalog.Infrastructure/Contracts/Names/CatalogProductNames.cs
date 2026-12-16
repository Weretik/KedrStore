using BuildingBlocks.Application.Text;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Names;

namespace Catalog.Infrastructure.Contracts.Names;

/// <summary>Codes and names of products, also deleted ones, for matching sales report names (spec reports/001).</summary>
internal sealed class CatalogProductNames(IReadCatalogDbContext catalogDb) : ICatalogProductNames
{
    public async Task<IReadOnlyList<CatalogProductName>> ListAsync(CancellationToken cancellationToken)
    {
        var products = await catalogDb.Products.AsNoTracking().IgnoreQueryFilters()
            .Select(product => new { product.Id, product.Name })
            .ToListAsync(cancellationToken);
        return products.Select(product => new CatalogProductName(product.Id.Value, product.Name)).ToList();
    }

    public async Task<IReadOnlyList<CatalogProductName>> SearchAsync(string search, int limit,
        CancellationToken cancellationToken)
    {
        var query = catalogDb.Products.AsNoTracking().IgnoreQueryFilters();
        if (int.TryParse(search.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var code)
            && code is > 0 and <= ProductId.MaxValue)
        {
            var id = ProductId.Create(code);
            query = query.Where(product => product.Id == id);
        }
        else
        {
            // Database rules 2.1: every word must match; the trigram index on the name serves ILIKE.
            foreach (var pattern in SearchWords.Patterns(search))
                query = query.Where(product =>
                    EF.Functions.ILike(product.Name, pattern, SearchWords.EscapeCharacter));
        }

        var products = await query.OrderBy(product => product.Name).ThenBy(product => product.Id)
            .Take(limit)
            .Select(product => new { product.Id, product.Name })
            .ToListAsync(cancellationToken);
        return products.Select(product => new CatalogProductName(product.Id.Value, product.Name)).ToList();
    }

    public async Task<CatalogProductName?> FindAsync(int productId, CancellationToken cancellationToken)
    {
        if (productId is <= 0 or > ProductId.MaxValue)
            return null;
        var id = ProductId.Create(productId);
        var product = await catalogDb.Products.AsNoTracking().IgnoreQueryFilters()
            .Where(product => product.Id == id)
            .Select(product => new { product.Id, product.Name })
            .FirstOrDefaultAsync(cancellationToken);
        return product is null ? null : new CatalogProductName(product.Id.Value, product.Name);
    }
}
