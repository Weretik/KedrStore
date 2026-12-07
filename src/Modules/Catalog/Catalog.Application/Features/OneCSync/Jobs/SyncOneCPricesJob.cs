using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Features.OneCSync.Source;
using Catalog.Application.Features.OneCSync.Sync;
using BuildingBlocks.Domain.Abstractions.Errors;
using Catalog.Application.Features.OneCSync.Source.Prices;

namespace Catalog.Application.Features.OneCSync.Jobs;

/// <summary>
/// Brings the prices of one 1C root in line with 1C. It reads the products and prices it needs in two queries and saves
/// once, so a price list is replaced as a whole (database rules 1.2 and 3.1).
/// </summary>
public sealed class SyncOneCPricesJob(
    IOneCClient oneC,
    ICatalogRepository<ProductPrice> priceRepo,
    IReadCatalogDbContext db,
    IProductListProjectionRebuilder productListProjectionRebuilder,
    ILogger<SyncOneCPricesJob> logger)
{
    public async Task RunAsync(
        string rootCategoryOneCId,
        CancellationToken cancellationToken,
        bool rebuildProjection = true)
    {
        var pricesOneC = await oneC.GetProductPricesAsync(rootCategoryOneCId, cancellationToken);
        logger.LogInformation("Received {Count} prices from 1C for root {Root}", pricesOneC.Count, rootCategoryOneCId);

        if (pricesOneC.Count == 0)
            return;

        // 1C may send one price twice; the last one wins, so the unique (product, price type) index holds.
        var deduped = pricesOneC
            .GroupBy(x => (x.ProductId, x.PriceTypeId))
            .Select(g => g.Last())
            .ToList();

        var productIds = deduped.Select(x => ProductId.Create(x.ProductId)).Distinct().ToArray();
        // Tracked on purpose: the prices found here are updated or removed and saved below.
        var existing = await db.ProductPrices
            .Where(price => productIds.Contains(price.ProductId))
            .ToDictionaryAsync(price => (price.ProductId, price.PriceTypeId), cancellationToken);

        // Spec sales/010 R-02: 1C sends no currency, so each price takes its price type's.
        var currencies = await db.PriceTypes.AsNoTracking()
            .Select(type => new { type.Id, type.Currency })
            .ToDictionaryAsync(type => type.Id, type => type.Currency, cancellationToken);

        var removed = RemoveMissing(deduped, existing.Values, rootCategoryOneCId);
        var (added, changed, kept) = await AddOrUpdateAsync(deduped, existing, productIds, currencies,
            rootCategoryOneCId, cancellationToken);
        await priceRepo.SaveChangesAsync(cancellationToken);

        if (rebuildProjection)
            await productListProjectionRebuilder.RebuildAsync(cancellationToken);

        logger.LogInformation(
            "SyncOneCPricesJob finished for {Root}: added {Added}, changed {Changed}, removed {Removed}, " +
            "kept as locked by the price file {Kept}",
            rootCategoryOneCId, added, changed, removed, kept);
    }

    /// <summary>
    /// Removes this root's prices of the received products that 1C no longer sends, except prices locked by the owner's
    /// price file (spec catalog/010 RP-05).
    /// </summary>
    private int RemoveMissing(IReadOnlyList<OneCPriceDto> priceDtos, IEnumerable<ProductPrice> existing,
        string productTypeIdOneC)
    {
        var keepKeys = priceDtos
            .Select(x => (ProductId.Create(x.ProductId), PriceTypeId.Create(x.PriceTypeId)))
            .ToHashSet();

        var toDelete = existing
            .Where(p => p.ProductTypeIdOneC == productTypeIdOneC && p.CanBeRemovedByOneC &&
                        !keepKeys.Contains((p.ProductId, p.PriceTypeId)))
            .ToList();

        foreach (var price in toDelete)
            db.ProductPrices.Remove(price);
        return toDelete.Count;
    }

    private async Task<(int Added, int Changed, int Kept)> AddOrUpdateAsync(IReadOnlyList<OneCPriceDto> priceDtos,
        IReadOnlyDictionary<(ProductId, PriceTypeId), ProductPrice> existing, ProductId[] productIds,
        IReadOnlyDictionary<PriceTypeId, CurrencyCode> currencies, string productTypeIdOneC,
        CancellationToken cancellationToken)
    {
        // A price of a product that is not in the catalogue would break the foreign key, so it is skipped.
        var knownProducts = (await db.Products.AsNoTracking()
                .Where(product => productIds.Contains(product.Id))
                .Select(product => product.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var (added, changed, kept) = (0, 0, 0);
        var unknownTypes = new SortedSet<int>();
        foreach (var item in priceDtos)
        {
            var productId = ProductId.Create(item.ProductId);
            if (!knownProducts.Contains(productId)) continue;

            var priceTypeId = PriceTypeId.Create(item.PriceTypeId);
            if (!currencies.TryGetValue(priceTypeId, out var currency))
            {
                // A price of a type we do not know has no currency yet; the next sync after the type sync brings it.
                unknownTypes.Add(priceTypeId.Value);
                continue;
            }

            var priceValue = Money.Create(item.Price, currency).Value;

            if (existing.TryGetValue((productId, priceTypeId), out var price))
            {
                var updated = price.UpdateFromOneC(priceValue);
                if (updated.IsSuccess)
                    changed++;
                // A price locked by the owner's price file keeps its amount (spec catalog/010 RP-05).
                else if (updated.Error!.Code == ProductPriceErrors.LockedFromOneC().Code)
                    kept++;
                else
                    LogSkipped(productId, updated.Error!);
                continue;
            }

            var created = ProductPrice.Create(
                productTypeIdOneC: productTypeIdOneC,
                productId: productId,
                priceTypeId: priceTypeId,
                price: priceValue);
            if (created.IsFailure)
            {
                LogSkipped(productId, created.Error!);
                continue;
            }

            await priceRepo.AddAsync(created.Value, cancellationToken);
            added++;
        }

        if (unknownTypes.Count > 0)
            logger.LogWarning("Skipped 1C prices of unknown price types {PriceTypeIds}; the price type sync adds them",
                string.Join(", ", unknownTypes));
        return (added, changed, kept);
    }

    private void LogSkipped(ProductId productId, DomainError error)
        => logger.LogWarning("Skipping a price from 1C for ProductId={ProductId}: {Error}", productId.Value, error.Message);
}
