using Microsoft.Extensions.DependencyInjection;
using Sales.Application.Features.OneCSync.Jobs;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Sales;

/// <summary>«Співробітники з 1С»: the employee list.</summary>
internal sealed class EmployeesTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.Employees;

    public async Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var result = await services.GetRequiredService<SyncOneCEmployeesJob>().RunAsync(cancellationToken);
        return $"Співробітники: нових {result.Added}, оновлено {result.Updated}, видалено {result.Removed}.";
    }
}
