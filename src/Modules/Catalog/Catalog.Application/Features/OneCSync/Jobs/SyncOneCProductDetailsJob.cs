using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Features.OneCSync.Source;
using Catalog.Application.Features.OneCSync.Mapping;
using Catalog.Application.Features.OneCSync.Sync;
using Catalog.Application.Features.Slugs.Shared;
using Catalog.Application.Features.OneCSync.Sync.Translations;
using Catalog.Application.Features.OneCSync.Sync.Products;
using Catalog.Application.Features.OneCSync.Sync.Categories;

namespace Catalog.Application.Features.OneCSync.Jobs;

public sealed class SyncOneCProductDetailsJob(
    IOneCClient oneC,
    ICatalogRepository<Product> productRepo,
    ICatalogRepository<ProductCategory> categoryRepo,
    ISlugService slugService,
    ProductTranslationImporter translationImporter,
    IOptionsSnapshot<RootCategoryId> rootCategoryOptions,
    IProductListProjectionRebuilder productListProjectionRebuilder,
    ILogger<SyncOneCProductDetailsJob> logger)
{
    private const string Phase = "Product details import";

    public async Task RunAsync(
        string rootCategoryId,
        CancellationToken cancellationToken,
        bool rebuildProjection = true)
    {
        var fetchTimer = Stopwatch.StartNew();
        var productsOneC = await oneC.GetProductDetailsAsync(rootCategoryId, cancellationToken);
        logger.LogInformation(
            "Received {Count} products from 1C for {Root} in {ElapsedMs} ms.",
            productsOneC.Count, rootCategoryId, fetchTimer.ElapsedMilliseconds);

        if (productsOneC.Count == 0)
            return;

        var isCosmosRoot = string.Equals(
            rootCategoryId,
            rootCategoryOptions.Value.CosmosRootCategoryId,
            StringComparison.Ordinal);

        CategoryNameMap? categoryNames = null;
        int? fallbackCategoryId = null;
        if (isCosmosRoot)
        {
            fallbackCategoryId = rootCategoryOptions.Value.CosmosCategoryId;
        }
        else
        {
            // 1C gives a product only its folder as text; the folder list lets it match by path, not by a shared name.
            var folders = await oneC.GetCategoriesAsync(rootCategoryId, cancellationToken);
            var rows = await categoryRepo.ListAsync(new ActiveCategoryNamesByRootSpec(rootCategoryId), cancellationToken);
            categoryNames = new CategoryNameMap(rows, folders);
        }

        var products = CatalogMapper.MapProduct(productsOneC, categoryNames, rootCategoryId, fallbackCategoryId);
        categoryNames?.LogSummary(logger, rootCategoryId);

        if (products.Count < productsOneC.Count)
        {
            logger.LogWarning(
                "OneC returned duplicate product IDs for root {Root}. Duplicates were ignored. Received: {ReceivedCount}; distinct: {DistinctCount}.",
                rootCategoryId,
                productsOneC.Count,
                products.Count);
        }

        if (isCosmosRoot)
            products = await ExcludeProductsOwnedByOtherRootsAsync(products, rootCategoryId, cancellationToken);

        if (products.Count == 0)
        {
            logger.LogWarning(
                "All mapped Cosmos products are already owned by another root. Catalog data was not changed.");
            return;
        }

        var counters = new ImportCounters { Received = products.Count };
        var syncedProductIds = await ApplyAsync(products, rootCategoryId, counters, cancellationToken);
        counters.Log(logger, Phase, rootCategoryId);

        await translationImporter.ImportAsync(syncedProductIds, cancellationToken);

        if (rebuildProjection)
            await productListProjectionRebuilder.RebuildAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ProductRowOneCDto>> ExcludeProductsOwnedByOtherRootsAsync(
        IReadOnlyList<ProductRowOneCDto> products,
        string cosmosRootId,
        CancellationToken cancellationToken)
    {
        var productIds = products.Select(product => ProductId.Create(product.Id)).ToArray();
        var conflicts = await productRepo.ListAsync(
            new ProductsByIdsFromOtherRootsSpec(productIds, cosmosRootId),
            cancellationToken);
        var conflictingIds = conflicts.Select(product => product.Id.Value).ToHashSet();

        if (conflictingIds.Count == 0)
            return products;

        logger.LogWarning(
            "Skipping {ConflictCount} Cosmos products because their IDs are already owned by another root.",
            conflictingIds.Count);

        return products
            .Where(product => !conflictingIds.Contains(product.Id))
            .ToList();
    }

    /// <summary>Creates, updates, restores, and soft-deletes the products of the root in one save.</summary>
    private async Task<IReadOnlyCollection<ProductId>> ApplyAsync(
        IReadOnlyList<ProductRowOneCDto> productDtos,
        string rootCategoryId,
        ImportCounters counters,
        CancellationToken cancellationToken)
    {
        var existingById = (await productRepo.ListAsync(new ProductsByRootSpec(rootCategoryId), cancellationToken))
            .ToDictionary(product => product.Id.Value);
        var now = DateTimeOffset.UtcNow;
        var created = new List<Product>();
        var synced = new List<ProductId>(productDtos.Count);
        SlugAllocator? slugs = null;

        foreach (var item in productDtos)
        {
            if (existingById.TryGetValue(item.Id, out var existing))
            {
                var categoryId = item.CategoryId is { } resolved ? ProductCategoryId.Create(resolved) : existing.CategoryId;
                var fromOneC = existing.UpdateFromOneC(item.Name, categoryId,
                    item.QuantityInPack, item.ExportToSite, item.IsNew, item.IsSale, now, item.Manufacturer);
                if (fromOneC.IsFailure)
                {
                    logger.LogWarning("Skipping product {ProductId} from 1C: {Error}", item.Id, fromOneC.Error!.Message);
                    counters.Skipped++;
                    synced.Add(existing.Id);
                    continue;
                }

                var restored = existing.Restore(now);
                var updated = fromOneC.Value;

                if (restored) counters.Restored++;
                else if (updated) counters.Updated++;
                else counters.Unchanged++;

                synced.Add(existing.Id);
                continue;
            }

            if (item.CategoryId is not { } newCategoryId)
            {
                counters.Skipped++;
                continue;
            }

            slugs ??= await slugService.LoadAllocatorAsync(CatalogEntityType.Product, cancellationToken);
            var createdProduct = Product.Create(
                id: ProductId.Create(item.Id),
                productTypeIdOneC: item.ProductTypeIdOneC,
                name: item.Name,
                productSlug: slugs.Allocate(item.Name),
                categoryId: ProductCategoryId.Create(newCategoryId),
                createdDate: now,
                stock: item.Stock,
                qtyInPack: item.QuantityInPack,
                isNew: item.IsNew,
                isSale: item.IsSale,
                exportToSite: item.ExportToSite,
                manufacturer: item.Manufacturer);
            if (createdProduct.IsFailure)
            {
                logger.LogWarning("Skipping new product {ProductId} from 1C: {Error}", item.Id,
                    createdProduct.Error!.Message);
                counters.Skipped++;
                continue;
            }

            var product = createdProduct.Value;
            created.Add(product);
            synced.Add(product.Id);
            counters.Created++;
        }

        MarkMissingDeleted(existingById.Values, productDtos, rootCategoryId, counters, now);

        if (created.Count > 0)
            await productRepo.AddRangeAsync(created, cancellationToken);

        await productRepo.SaveChangesAsync(cancellationToken);
        return synced;
    }

    private void MarkMissingDeleted(
        IEnumerable<Product> existing,
        IReadOnlyList<ProductRowOneCDto> productDtos,
        string rootCategoryId,
        ImportCounters counters,
        DateTimeOffset now)
    {
        var receivedIds = productDtos.Select(product => product.Id).ToHashSet();
        var active = existing.Where(product => !product.IsDeleted).ToList();
        var missing = active.Where(product => !receivedIds.Contains(product.Id.Value)).ToList();

        if (!MassDeletionGuard.Allows(active.Count, missing.Count))
        {
            counters.GuardBlocked = missing.Count;
            logger.LogError(
                "Mass deletion guard blocked soft-deleting {MissingCount} of {ActiveCount} active products for {Root}. Nothing was deleted.",
                missing.Count, active.Count, rootCategoryId);
            return;
        }

        foreach (var product in missing)
        {
            if (product.MarkDeleted(now))
                counters.Deleted++;
        }
    }
}
