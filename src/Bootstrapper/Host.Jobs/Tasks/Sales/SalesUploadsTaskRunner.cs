using Microsoft.Extensions.DependencyInjection;
using Reports.Application.Features.Uploads.Queue;
using Scheduling.Application.Features.Catalog;

namespace Host.Jobs.Tasks.Sales;

/// <summary>
/// «Обробка завантажень звітів» (reports/001 R-13, reports/003 S-2): the sales and movement report files waiting in the
/// Reports queues.
/// </summary>
internal sealed class SalesUploadsTaskRunner : IScheduledTaskRunner
{
    public string Key => ScheduledTaskKeys.SalesUploads;

    public Task<string> RunAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<ProcessReportUploadsJob>().RunAsync(cancellationToken);
}
