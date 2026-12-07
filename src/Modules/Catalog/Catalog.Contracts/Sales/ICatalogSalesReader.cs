namespace Catalog.Contracts.Sales;

/// <summary>Catalog data that order taking needs: product names, stock, categories, prices, and their currencies.</summary>
public interface ICatalogSalesReader
{
    /// <summary>Products that exist among <paramref name="productIds"/>; unknown IDs are skipped.</summary>
    Task<IReadOnlyList<SalesProduct>> GetProductsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);

    /// <summary>Every category with its parent, for walking up the category tree.</summary>
    Task<IReadOnlyDictionary<int, int?>> GetCategoryParentsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Prices of the products for every price type, each in its price type's currency (spec sales/010 R-02). Nothing is
    /// converted between currencies.
    /// </summary>
    Task<IReadOnlyList<SalesProductPrice>> GetPricesAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);

    /// <summary>Every price type with its name and currency, «UAH» or «USD» (about fifteen rows).</summary>
    Task<IReadOnlyList<SalesPriceType>> GetPriceTypesAsync(CancellationToken cancellationToken);

    /// <summary>The currency of the site's retail price type; null while 1C has not sent the type.</summary>
    Task<string?> GetRetailPriceCurrencyAsync(CancellationToken cancellationToken);
}

public sealed record SalesProduct(int Id, string Name, int CategoryId, decimal Stock);

/// <param name="Currency">«UAH» or «USD»: the price type's currency.</param>
public sealed record SalesPriceType(int Id, string Name, string Currency);

/// <param name="Currency">«UAH» or «USD»: the price type's currency.</param>
public sealed record SalesProductPrice(int ProductId, int PriceTypeId, decimal Amount, string Currency);
