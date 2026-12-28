using Catalog.Application.Features.OneCSync.Jobs.Warehouses;
using Microsoft.Extensions.DependencyInjection;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Catalog.Warehouses;

/// <summary>«Склади з 1С»: the warehouse list.</summary>
internal sealed class WarehousesTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.Warehouses;

    public async Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var result = await services.GetRequiredService<SyncOneCWarehousesJob>().RunAsync(cancellationToken);
        return $"Склади: отримано {result.Received}, нових {result.Created}, зникло в 1С {result.Deleted}.";
    }
}
