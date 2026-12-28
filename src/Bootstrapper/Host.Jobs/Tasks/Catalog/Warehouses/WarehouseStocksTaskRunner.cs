using Catalog.Application.Features.OneCSync.Jobs.Warehouses;
using Microsoft.Extensions.DependencyInjection;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Catalog.Warehouses;

/// <summary>
/// «Залишки по складах з 1С»: the warehouse list first, so stock of a new warehouse is not skipped, then every root.
/// </summary>
internal sealed class WarehouseStocksTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.WarehouseStocks;

    public async Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await services.GetRequiredService<SyncOneCWarehousesJob>().RunAsync(cancellationToken);
        var stocks = services.GetRequiredService<SyncOneCWarehouseStocksJob>();
        var (received, skipped) = (0, 0);
        foreach (var root in OneCRoots.Of(services))
        {
            var result = await stocks.RunAsync(root, cancellationToken);
            received += result.Received;
            skipped += result.Skipped;
        }

        return $"Залишки по складах: отримано {received}, пропущено {skipped}.";
    }
}
