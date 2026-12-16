using System.Globalization;
using Catalog.Contracts.Names;
using Reports.Application.Abstractions.Directory;

namespace Reports.Infrastructure.Adapters.Catalog;

/// <summary>The Admin products, through the Catalog contract, as names a report product can be linked with.</summary>
internal sealed class ProductNameDirectory(ICatalogProductNames products) : INameDirectory
{
    public NameLinkKind Kind => NameLinkKind.Product;

    public async Task<IReadOnlyList<DirectoryEntry>> ListAllAsync(CancellationToken cancellationToken) =>
        (await products.ListAsync(cancellationToken)).Select(Entry).ToList();

    public async Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string search, int limit,
        CancellationToken cancellationToken) =>
        (await products.SearchAsync(search, limit, cancellationToken)).Select(Entry).ToList();

    public async Task<DirectoryEntry?> FindAsync(string code, CancellationToken cancellationToken)
    {
        if (!int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            return null;
        var product = await products.FindAsync(id, cancellationToken);
        return product is null ? null : Entry(product);
    }

    private static DirectoryEntry Entry(CatalogProductName product) =>
        new(product.Id.ToString(CultureInfo.InvariantCulture), product.Name);
}
