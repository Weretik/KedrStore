using Microsoft.Extensions.Logging;
using Sales.Application.Abstractions.Employees;
using Sales.Domain.Employees;

namespace Sales.Application.Features.OneCSync.Jobs;

/// <summary>
/// «Співробітники з 1С»: a full copy of the 1C employee list (spec sales/012). Nothing in it is ours, so an employee 1C
/// no longer sends is removed; an empty answer changes nothing.
/// </summary>
public sealed class SyncOneCEmployeesJob(
    IOneCEmployeeSource oneC,
    ISalesRepository<OneCEmployee> employees,
    TimeProvider clock,
    ILogger<SyncOneCEmployeesJob> logger)
{
    public async Task<OneCEmployeesSyncResult> RunAsync(CancellationToken cancellationToken)
    {
        var received = await oneC.GetEmployeesAsync(cancellationToken);
        if (received.Count == 0)
        {
            logger.LogWarning("1C sent no employees; the list stays as it was.");
            return new OneCEmployeesSyncResult(0, 0, 0, 0);
        }

        var now = clock.GetUtcNow();
        var existing = (await employees.ListAsync(cancellationToken)).ToDictionary(employee => employee.Id);
        var sent = new HashSet<OneCEmployeeId>();
        var (added, updated, skipped) = (0, 0, 0);
        foreach (var item in received)
        {
            var id = OneCEmployeeId.Create(item.Id);
            if (id.IsFailure || !sent.Add(id.Value))
            {
                skipped++;
                continue;
            }

            if (existing.TryGetValue(id.Value, out var employee))
            {
                if (employee.UpdateFromOneC(item.Name, item.Email, item.Phone, now).IsSuccess) updated++;
                else skipped++;
                continue;
            }

            var created = OneCEmployee.Create(id.Value, item.Name, item.Email, item.Phone, now);
            if (created.IsFailure)
            {
                skipped++;
                continue;
            }

            await employees.AddAsync(created.Value, cancellationToken);
            added++;
        }

        // A row without a code cannot prove who is gone, so nobody is removed in that run.
        var gone = received.All(item => OneCEmployeeId.Create(item.Id).IsSuccess)
            ? existing.Values.Where(employee => !sent.Contains(employee.Id)).ToArray()
            : [];
        await employees.DeleteRangeAsync(gone, cancellationToken);
        await employees.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Employee sync: added {Added}, updated {Updated}, removed {Removed}, skipped {Skipped}",
            added, updated, gone.Length, skipped);
        return new OneCEmployeesSyncResult(added, updated, gone.Length, skipped);
    }
}
