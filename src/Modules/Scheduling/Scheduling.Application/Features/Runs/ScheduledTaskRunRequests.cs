using Scheduling.Application.Features.Tasks.Shared;
using Scheduling.Contracts.Tasks;

namespace Scheduling.Application.Features.Runs;

/// <summary>
/// A run asked by another module (reports/001 R-13), the same request as «Запустити зараз» (R-08). A request that
/// races the tick fails on the task's version and is reported as running, so the caller asks again.
/// </summary>
public sealed class ScheduledTaskRunRequests(ISchedulingDbContext db, TimeProvider clock) : IScheduledTaskRunRequests
{
    public async Task<TaskRunRequestOutcome> RequestAsync(string key, string by, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var row = await ScheduledTaskRows.FindAsync(db, key, now, cancellationToken);
        if (row is null || row.Definition.RunsInTick)
            return TaskRunRequestOutcome.Unknown;

        var requested = row.Task.RequestRun(by, now);
        if (requested.IsFailure)
            return row.Task.State == TaskState.Running ? TaskRunRequestOutcome.Running : TaskRunRequestOutcome.AlreadyRequested;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return TaskRunRequestOutcome.Requested;
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskRunRequestOutcome.Running;
        }
    }
}
