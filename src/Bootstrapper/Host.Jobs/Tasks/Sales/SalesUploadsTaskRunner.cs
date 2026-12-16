using Microsoft.Extensions.DependencyInjection;
using Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Sales;

/// <summary>«Обробка завантажень продажів» (reports/001 R-13): the sales report files waiting in the Reports queue.</summary>
internal sealed class SalesUploadsTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.SalesUploads;

    public Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<ProcessSalesUploadsJob>().RunAsync(cancellationToken);
}
