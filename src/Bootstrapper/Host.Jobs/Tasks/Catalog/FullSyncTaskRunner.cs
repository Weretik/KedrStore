using Catalog.Application.Features.OneCSync.Jobs;
using Host.Jobs.Tasks.Catalog.Warehouses;
using Host.Jobs.Tasks.Sales;
using Microsoft.Extensions.DependencyInjection;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Catalog;

/// <summary>
/// «Повне оновлення з 1С» and <c>--job=full</c>: the whole catalogue, then the warehouses, the stock by warehouse and the
/// employees (spec catalog/017 WS-07). They run last, so a failure there leaves the catalogue updated.
/// </summary>
internal sealed class FullSyncTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.FullSync;

    public async Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await services.GetRequiredService<SyncOneCFullJob>().RunAsync(cancellationToken);
        // The stock runner refreshes the warehouse list itself.
        var warehouses = await new WarehouseStocksTaskRunner().RunAsync(services, cancellationToken);
        var employees = await new EmployeesTaskRunner().RunAsync(services, cancellationToken);
        return $"Каталог, залишки й ціни оновлено повністю. {warehouses} {employees}";
    }
}
