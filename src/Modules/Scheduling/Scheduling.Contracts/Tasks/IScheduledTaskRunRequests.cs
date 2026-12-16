namespace Scheduling.Contracts.Tasks;

/// <summary>How a request to run a task went.</summary>
public enum TaskRunRequestOutcome
{
    /// <summary>The next tick starts the task.</summary>
    Requested,

    /// <summary>A run was already requested; the next tick starts it.</summary>
    AlreadyRequested,

    /// <summary>The task runs now; ask again after it ends, or the new work may wait for its next run.</summary>
    Running,

    /// <summary>No task with this key in the catalogue.</summary>
    Unknown,
}

/// <summary>
/// Lets another module ask «Фонові задачі» to run one of its tasks, as «Запустити зараз» does (platform/007 R-08). The
/// call saves the request at once; the module calls it from an outbox handler, after its own data is committed.
/// </summary>
public interface IScheduledTaskRunRequests
{
    Task<TaskRunRequestOutcome> RequestAsync(string key, string by, CancellationToken cancellationToken);
}
