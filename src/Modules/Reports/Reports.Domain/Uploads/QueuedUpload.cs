namespace Reports.Domain.Uploads;

/// <summary>
/// A report file waiting for, going through or done with the background processing (reports/001 R-13, reports/003
/// S-2). The file is kept only until the upload finishes; the status, the result or the reason stay. Each report kind
/// is its own aggregate over this state machine, with its own id and result.
/// </summary>
public abstract class QueuedUpload<TId, TResult> : BaseAuditableEntity<TId>
    where TResult : struct
{
    public string FileName { get; protected set; } = null!;
    public long Size { get; protected set; }
    public UploadStatus Status { get; protected set; }
    public int Attempts { get; protected set; }
    public DateTimeOffset? StartedAt { get; protected set; }
    public DateTimeOffset? FinishedAt { get; protected set; }
    public string? Error { get; protected set; }
    public TResult? Result { get; protected set; }

    /// <summary>The file; null once the upload has finished.</summary>
    public byte[]? Content { get; protected set; }

    /// <summary>The checked file name, or the error for an empty file or a name that is too long.</summary>
    protected static DomainResult<string> CheckFile(string fileName, byte[] content)
    {
        if (content.Length == 0)
            return UploadErrors.Empty();
        var name = string.IsNullOrWhiteSpace(fileName) ? "report.xlsx" : fileName.Trim();
        if (name.Length > UploadErrors.FileNameMaxLength)
            return UploadErrors.FileNameTooLong(name.Length);
        return name;
    }

    /// <summary>Fills a new upload «в черзі».</summary>
    protected void Queue(TId id, string fileName, byte[] content, DateTimeOffset now)
    {
        Id = id;
        FileName = fileName;
        Size = content.LongLength;
        Status = UploadStatus.Queued;
        Content = content;
        MarkAsCreated(now);
    }

    /// <summary>The background task takes the upload.</summary>
    public DomainResult Start(DateTimeOffset now)
    {
        if (Status != UploadStatus.Queued)
            return UploadErrors.NotQueued();
        Status = UploadStatus.Processing;
        Attempts++;
        StartedAt = now;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    /// <summary>
    /// A job stopped while the upload was «в обробці»: it waits again, or fails after
    /// <see cref="UploadErrors.MaxAttempts"/> starts.
    /// </summary>
    public DomainResult Interrupt(DateTimeOffset now)
    {
        if (Status != UploadStatus.Processing)
            return UploadErrors.NotProcessing();
        if (Attempts >= UploadErrors.MaxAttempts)
            return Fail(UploadErrors.InterruptedTooOften, now);
        Status = UploadStatus.Queued;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    public DomainResult Complete(TResult result, DateTimeOffset now)
    {
        if (Status != UploadStatus.Processing)
            return UploadErrors.NotProcessing();
        Status = UploadStatus.Done;
        Result = result;
        Finish(now);
        return DomainResult.Success();
    }

    public DomainResult Fail(string reason, DateTimeOffset now)
    {
        if (Status != UploadStatus.Processing)
            return UploadErrors.NotProcessing();
        Status = UploadStatus.Failed;
        var text = string.IsNullOrWhiteSpace(reason) ? "Невідома помилка." : reason.Trim();
        Error = text.Length <= UploadErrors.ErrorMaxLength ? text : text[..(UploadErrors.ErrorMaxLength - 1)] + "…";
        Finish(now);
        return DomainResult.Success();
    }

    private void Finish(DateTimeOffset now)
    {
        FinishedAt = now;
        Content = null;
        MarkAsUpdated(now);
    }
}
