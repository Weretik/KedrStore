namespace Catalog.Contracts.Names;

/// <summary>Product codes and names, for modules that match product names from outside reports (spec reports/001).</summary>
public interface ICatalogProductNames
{
    /// <summary>Every product, also the ones taken off the assortment.</summary>
    Task<IReadOnlyList<CatalogProductName>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Products whose name has every word of <paramref name="search"/>, or whose code is it; at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<CatalogProductName>> SearchAsync(string search, int limit, CancellationToken cancellationToken);

    /// <summary>The product with this 1C code, or null.</summary>
    Task<CatalogProductName?> FindAsync(int productId, CancellationToken cancellationToken);
}

/// <param name="Id">The product's 1C code.</param>
public sealed record CatalogProductName(int Id, string Name);
