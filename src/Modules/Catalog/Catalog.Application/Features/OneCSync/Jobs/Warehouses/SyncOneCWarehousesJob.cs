using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.OneCSync.Sync;
using Catalog.Domain.Warehouses;

namespace Catalog.Application.Features.OneCSync.Jobs.Warehouses;

/// <summary>
/// Brings the warehouse list in line with 1C (spec catalog/017 WS-01…WS-03): new warehouses are added, names follow 1C,
/// a warehouse 1C no longer sends becomes inactive, and the descriptions staff wrote stay.
/// </summary>
public sealed class SyncOneCWarehousesJob(
    IOneCClient oneC,
    ICatalogRepository<Warehouse> warehouses,
    TimeProvider clock,
    ILogger<SyncOneCWarehousesJob> logger)
{
    public async Task<ImportCounters> RunAsync(CancellationToken cancellationToken)
    {
        var counters = new ImportCounters();
        var received = await oneC.GetWarehousesAsync(cancellationToken);
        counters.Received = received.Count;
        if (received.Count == 0)
        {
            logger.LogWarning("1C sent no warehouses; the list stays as it was.");
            return counters;
        }

        var now = clock.GetUtcNow();
        var existing = (await warehouses.ListAsync(cancellationToken)).ToDictionary(warehouse => warehouse.Id);
        var sent = new HashSet<WarehouseId>();
        foreach (var item in received)
        {
            var id = WarehouseId.Create(item.Id);
            if (id.IsFailure || !sent.Add(id.Value))
            {
                counters.Skipped++;
                continue;
            }

            if (existing.TryGetValue(id.Value, out var warehouse))
            {
                Count(warehouse.UpdateFromOneC(item.Name, now).IsSuccess, () => counters.Updated++);
                continue;
            }

            var created = Warehouse.Create(id.Value, item.Name, now);
            Count(created.IsSuccess, () => counters.Created++);
            if (created.IsSuccess)
                await warehouses.AddAsync(created.Value, cancellationToken);
        }

        foreach (var gone in existing.Values.Where(warehouse => warehouse.IsActive && !sent.Contains(warehouse.Id)))
        {
            gone.Deactivate();
            counters.Deleted++;
        }

        await warehouses.SaveChangesAsync(cancellationToken);
        counters.Log(logger, "Warehouse sync", "all");
        return counters;

        void Count(bool succeeded, Action count)
        {
            if (succeeded) count();
            else counters.Skipped++;
        }
    }
}
