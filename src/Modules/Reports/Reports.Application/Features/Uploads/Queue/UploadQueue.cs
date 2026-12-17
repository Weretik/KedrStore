using System.Globalization;
using BuildingBlocks.Domain.Abstractions;

namespace Reports.Application.Features.Uploads.Queue;

/// <summary>
/// The queue of one report kind (reports/001 R-13, reports/003 S-2): uploads a stopped job left «в обробці» wait
/// again (or fail after their last attempt), then the waiting uploads are taken oldest first until none is left, so a
/// file that arrives during the run is taken too. A kind supplies only <see cref="ProcessAsync"/>.
/// </summary>
public abstract class UploadQueue<TUpload, TId, TResult>(
    IReportsRepository<TUpload> uploads,
    IReportsChangeTracker tracker,
    TimeProvider clock)
    where TUpload : QueuedUpload<TId, TResult>, IAggregateRoot
    where TId : notnull
    where TResult : struct
{
    protected IReportsChangeTracker Tracker => tracker;
    protected TimeProvider Clock => clock;

    /// <summary>Runs the queue; answers how many uploads ended «готово» and how many «помилка».</summary>
    public async Task<(int Done, int Failed)> RunAsync(CancellationToken cancellationToken)
    {
        await RequeueInterruptedAsync(cancellationToken);

        int done = 0, failed = 0;
        while (true)
        {
            tracker.Clear();
            var next = await uploads.FirstOrDefaultAsync(
                new UploadsInStatusSpec<TUpload, TId, TResult>(UploadStatus.Queued), cancellationToken);
            if (next is null || next.Start(clock.GetUtcNow()).IsFailure)
                break;
            await uploads.SaveChangesAsync(cancellationToken);

            if (await ProcessAsync(next, cancellationToken) == UploadStatus.Done)
                done++;
            else
                failed++;
        }

        return (done, failed);
    }

    /// <summary>The upload is «в обробці» and saved so; answers its final status.</summary>
    protected abstract Task<UploadStatus> ProcessAsync(TUpload upload, CancellationToken cancellationToken);

    protected Task<UploadStatus> FailAsync(TId id, string reason, CancellationToken cancellationToken) =>
        FinishAsync(id, upload => upload.Fail(reason, clock.GetUtcNow()), cancellationToken);

    protected Task<UploadStatus> CompleteAsync(TId id, TResult result, CancellationToken cancellationToken) =>
        FinishAsync(id, upload => upload.Complete(result, clock.GetUtcNow()), cancellationToken);

    /// <summary>A failure after some months names the months already stored.</summary>
    protected static string WithStored(string reason, IEnumerable<DateOnly> stored)
    {
        var months = stored.Select(month => month.ToString("MM.yyyy", CultureInfo.InvariantCulture)).ToList();
        return months.Count == 0 ? reason : $"{reason} Уже збережено місяці: {string.Join(", ", months)}.";
    }

    private async Task<UploadStatus> FinishAsync(TId id, Func<TUpload, DomainResult> finish,
        CancellationToken cancellationToken)
    {
        tracker.Clear();
        var upload = await uploads.GetByIdAsync(id, cancellationToken)
                     ?? throw new InvalidOperationException($"Upload {id} disappeared while processing.");
        var finished = finish(upload);
        if (finished.IsFailure)
            throw new InvalidOperationException($"Upload {id}: {finished.Error!.Message}");
        await uploads.SaveChangesAsync(cancellationToken);
        tracker.Clear();
        return upload.Status;
    }

    /// <summary>
    /// The task runs once at a time, so an upload still «в обробці» at the start was left by a stopped job.
    /// </summary>
    private async Task RequeueInterruptedAsync(CancellationToken cancellationToken)
    {
        var interrupted = await uploads.ListAsync(
            new UploadsInStatusSpec<TUpload, TId, TResult>(UploadStatus.Processing), cancellationToken);
        if (interrupted.Count == 0)
            return;
        var now = clock.GetUtcNow();
        foreach (var upload in interrupted)
            upload.Interrupt(now);
        await uploads.SaveChangesAsync(cancellationToken);
    }
}
