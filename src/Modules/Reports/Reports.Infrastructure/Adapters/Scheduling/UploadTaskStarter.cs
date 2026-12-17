using BuildingBlocks.Application.Outbox;
using Reports.Application.Features.Uploads.Messages;
using Scheduling.Contracts.Tasks;

namespace Reports.Infrastructure.Adapters.Scheduling;

/// <summary>
/// Reports/001 R-13, reports/003 S-2: delivers <see cref="SalesUploadQueued"/> or <see cref="StockUploadQueued"/> by
/// asking «Фонові задачі» to run the upload processing task. While the task runs, the message waits a minute and asks
/// again, so an upload that came after the run took its last file is not left waiting. A repeat only asks again.
/// </summary>
internal sealed class UploadTaskStarter<TMessage>(IScheduledTaskRunRequests runs, TimeProvider clock)
    : IOutboxMessageHandler<TMessage>
    where TMessage : IOutboxMessage
{
    public const string RequestedBy = "Звіти: завантаження файлу";
    private static readonly TimeSpan WhileRunning = TimeSpan.FromMinutes(1);

    public async Task<OutboxHandlingResult> HandleAsync(TMessage message, Guid messageId,
        CancellationToken cancellationToken) =>
        await runs.RequestAsync(ReportUploadsTask.Key, RequestedBy, cancellationToken) switch
        {
            TaskRunRequestOutcome.Requested or TaskRunRequestOutcome.AlreadyRequested => OutboxHandlingResult.Delivered,
            TaskRunRequestOutcome.Running => OutboxHandlingResult.RetryAt(clock.GetUtcNow() + WhileRunning),
            _ => OutboxHandlingResult.Failed($"Фонової задачі «{ReportUploadsTask.Key}» немає."),
        };
}
