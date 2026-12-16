using BuildingBlocks.Application.Outbox;
using Reports.Application.Features.SalesUploads.Messages;
using Scheduling.Contracts.Tasks;

namespace Reports.Infrastructure.Adapters.Scheduling;

/// <summary>
/// R-13: delivers <see cref="SalesUploadQueued"/> by asking «Фонові задачі» to run the processing task. While the task
/// runs, the message waits a minute and asks again, so an upload that came after the run took its last file is not
/// left waiting. A repeat only asks again.
/// </summary>
internal sealed class SalesUploadTaskStarter(IScheduledTaskRunRequests runs, TimeProvider clock)
    : IOutboxMessageHandler<SalesUploadQueued>
{
    public const string RequestedBy = "Звіти: завантаження продажів";
    private static readonly TimeSpan WhileRunning = TimeSpan.FromMinutes(1);

    public async Task<OutboxHandlingResult> HandleAsync(SalesUploadQueued message, Guid messageId,
        CancellationToken cancellationToken) =>
        await runs.RequestAsync(SalesUploadsTask.Key, RequestedBy, cancellationToken) switch
        {
            TaskRunRequestOutcome.Requested or TaskRunRequestOutcome.AlreadyRequested => OutboxHandlingResult.Delivered,
            TaskRunRequestOutcome.Running => OutboxHandlingResult.RetryAt(clock.GetUtcNow() + WhileRunning),
            _ => OutboxHandlingResult.Failed($"Фонової задачі «{SalesUploadsTask.Key}» немає."),
        };
}
