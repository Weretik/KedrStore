using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Pricing;
using Catalog.Contracts.Sales;
using Catalog.Domain.Products;

namespace Catalog.Infrastructure.Contracts.Sales;

internal sealed class CatalogSalesReader(IReadCatalogDbContext catalogDb, IOptions<CatalogPricingOptions> pricing)
    : ICatalogSalesReader
{
    public async Task<IReadOnlyList<SalesProduct>> GetProductsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];

        var ids = productIds.Distinct().Select(ProductId.Create).ToArray();
        var products = await catalogDb.Products.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.CategoryId, x.Stock })
            .ToListAsync(cancellationToken);
        return products.Select(x => new SalesProduct(x.Id.Value, x.Name, x.CategoryId.Value, x.Stock)).ToArray();
    }

    public async Task<IReadOnlyDictionary<int, int?>> GetCategoryParentsAsync(CancellationToken cancellationToken)
        => (await catalogDb.Categories.AsNoTracking()
                .Select(x => new { x.Id, x.ParentId })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.Id.Value, x => x.ParentId?.Value);

    public async Task<IReadOnlyList<SalesProductPrice>> GetPricesAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];

        var ids = productIds.Distinct().Select(ProductId.Create).ToArray();
        var prices = await catalogDb.ProductPrices.AsNoTracking()
            .Where(x => ids.Contains(x.ProductId))
            .Select(x => new { x.ProductId, x.PriceTypeId, x.Amount, x.CurrencyIso })
            .ToListAsync(cancellationToken);
        return prices
            .Select(x => new SalesProductPrice(x.ProductId.Value, x.PriceTypeId.Value, x.Amount, x.CurrencyIso))
            .ToArray();
    }

    public async Task<IReadOnlyList<SalesPriceType>> GetPriceTypesAsync(CancellationToken cancellationToken)
        => (await catalogDb.PriceTypes.AsNoTracking()
                .Select(x => new { x.Id, x.PriceTypeName, x.Currency })
                .ToListAsync(cancellationToken))
            .Select(x => new SalesPriceType(x.Id.Value, x.PriceTypeName, x.Currency.Value))
            .ToArray();

    public async Task<string?> GetRetailPriceCurrencyAsync(CancellationToken cancellationToken)
    {
        var id = PriceTypeId.Create(pricing.Value.RetailPriceTypeId);
        var rows = await catalogDb.PriceTypes.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Currency)
            .ToListAsync(cancellationToken);
        return rows.Count == 0 ? null : rows[0].Value;
    }
}
