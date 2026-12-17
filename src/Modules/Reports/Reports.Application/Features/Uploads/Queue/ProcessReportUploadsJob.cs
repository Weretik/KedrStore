namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>
/// The task «Обробка завантажень продажів» (R-13): takes the waiting uploads oldest first until none is left, so a file
/// that arrives during the run is taken too. Answers the short summary «Фонові задачі» shows.
/// </summary>
public sealed class ProcessSalesUploadsJob(
    IReportsRepository<SalesUpload> uploads,
    IReportsChangeTracker tracker,
    SalesUploadProcessor processor,
    TimeProvider clock)
{
    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        await RequeueInterruptedAsync(cancellationToken);

        int done = 0, failed = 0;
        while (true)
        {
            tracker.Clear();
            var next = await uploads.FirstOrDefaultAsync(new SalesUploadsInStatusSpec(SalesUploadStatus.Queued),
                cancellationToken);
            if (next is null)
                break;
            if (next.Start(clock.GetUtcNow()).IsFailure)
                break;
            await uploads.SaveChangesAsync(cancellationToken);

            if (await processor.ProcessAsync(next, cancellationToken) == SalesUploadStatus.Done)
                done++;
            else
                failed++;
        }

        if (done == 0 && failed == 0)
            return "Немає файлів у черзі.";
        return failed == 0
            ? $"Оброблено файлів: {done}."
            : $"Оброблено файлів: {done}; з помилкою: {failed}.";
    }

    /// <summary>
    /// The task runs once at a time, so an upload still «в обробці» at the start was left by a stopped job: it waits
    /// again, or fails after its last attempt.
    /// </summary>
    private async Task RequeueInterruptedAsync(CancellationToken cancellationToken)
    {
        var interrupted = await uploads.ListAsync(new SalesUploadsInStatusSpec(SalesUploadStatus.Processing),
            cancellationToken);
        if (interrupted.Count == 0)
            return;
        var now = clock.GetUtcNow();
        foreach (var upload in interrupted)
            upload.Interrupt(now);
        await uploads.SaveChangesAsync(cancellationToken);
    }
}
