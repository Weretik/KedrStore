using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.OneCSync.Source.Warehouses;
using Catalog.Application.Features.OneCSync.Sync;
using Catalog.Domain.Warehouses;

namespace Catalog.Application.Features.OneCSync.Jobs.Warehouses;

/// <summary>
/// Replaces the stock by warehouse of one 1C root with what 1C sends (spec catalog/017 WS-04, WS-05): two reads and one
/// save. The product's total stock is another task's and is not touched.
/// </summary>
public sealed class SyncOneCWarehouseStocksJob(
    IOneCClient oneC,
    ICatalogRepository<Warehouse> warehouses,
    ICatalogRepository<WarehouseStock> stocks,
    IReadCatalogDbContext db,
    TimeProvider clock,
    ILogger<SyncOneCWarehouseStocksJob> logger)
{
    public async Task<ImportCounters> RunAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var counters = new ImportCounters();
        var received = await oneC.GetProductStocksByWarehouseAsync(rootCategoryId, cancellationToken);
        counters.Received = received.Count;
        if (received.Count == 0)
        {
            logger.LogWarning("1C sent no stock by warehouse for root {Root}; the stored stock stays.", rootCategoryId);
            return counters;
        }

        var active = (await warehouses.ListAsync(cancellationToken)).Where(warehouse => warehouse.IsActive).ToList();
        var wanted = Wanted(received, active.Select(warehouse => warehouse.Id).ToHashSet(), counters);
        var rootProducts = (await db.Products.AsNoTracking()
                .Where(product => product.ProductTypeIdOneC == rootCategoryId)
                .Select(product => product.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        // Tracked on purpose: the rows found here are changed or removed and saved below.
        var stored = await db.WarehouseStocks
            .Where(stock => db.Products.Any(product =>
                product.Id == stock.ProductId && product.ProductTypeIdOneC == rootCategoryId))
            .ToListAsync(cancellationToken);

        var gone = new List<WarehouseStock>();
        foreach (var stock in stored)
        {
            if (!wanted.Remove((stock.ProductId, stock.WarehouseId), out var quantity))
            {
                gone.Add(stock);
                counters.Deleted++;
            }
            else if (stock.Quantity == quantity)
                counters.Unchanged++;
            else
            {
                stock.ChangeQuantity(quantity).ThrowIfFailure();
                counters.Updated++;
            }
        }

        var added = new List<WarehouseStock>();
        foreach (var ((productId, warehouseId), quantity) in wanted)
        {
            // A row of a product the catalogue lacks would break the foreign key.
            if (!rootProducts.Contains(productId))
            {
                counters.Skipped++;
                continue;
            }

            added.Add(WarehouseStock.Create(productId, warehouseId, quantity).Value);
            counters.Created++;
        }

        await stocks.DeleteRangeAsync(gone, cancellationToken);
        await stocks.AddRangeAsync(added, cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var warehouse in active)
            warehouse.MarkStocksSynced(now);

        await warehouses.SaveChangesAsync(cancellationToken);
        counters.Log(logger, "Stock by warehouse sync", rootCategoryId);
        return counters;
    }

    /// <summary>The positive quantities by product and known warehouse; when 1C repeats a pair, the last one wins.</summary>
    private Dictionary<(ProductId, WarehouseId), decimal> Wanted(IReadOnlyList<OneCWarehouseStockDto> received,
        HashSet<WarehouseId> known, ImportCounters counters)
    {
        var wanted = new Dictionary<(ProductId, WarehouseId), decimal>();
        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var item in received)
        {
            var warehouseId = WarehouseId.Create(item.WarehouseId);
            if (item.ProductId is <= 0 or > ProductId.MaxValue || warehouseId.IsFailure || !known.Contains(warehouseId.Value))
            {
                if (warehouseId.IsSuccess && !known.Contains(warehouseId.Value))
                    unknown.Add(warehouseId.Value.Value);
                counters.Skipped++;
                continue;
            }

            var key = (ProductId.Create(item.ProductId), warehouseId.Value);
            var quantity = decimal.Round(item.Stock, WarehouseStock.QuantityDecimals);
            if (quantity > 0m)
                wanted[key] = quantity;
            else
                wanted.Remove(key);
        }

        if (unknown.Count > 0)
            logger.LogWarning("Skipped stock of warehouses 1C does not list: {WarehouseIds}", string.Join(", ", unknown));
        return wanted;
    }
}
