namespace Reports.Domain.SalesUploads;

/// <summary>
/// R-13: a sales report file waiting for, going through or done with the background processing. The file is kept
/// only until the upload finishes; the status, the result or the reason stay.
/// </summary>
public sealed class SalesUpload : BaseAuditableEntity<SalesUploadId>, IAggregateRoot
{
    private SalesUpload() { }

    public string FileName { get; private set; } = null!;
    public long Size { get; private set; }
    public SalesUploadSource Source { get; private set; }
    public SalesUploadStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public string? Error { get; private set; }
    public SalesUploadResult? Result { get; private set; }

    /// <summary>The file; null once the upload has finished.</summary>
    public byte[]? Content { get; private set; }

    public static DomainResult<SalesUpload> Create(string fileName, byte[] content, SalesUploadSource source,
        DateTimeOffset now)
    {
        if (content.Length == 0)
            return SalesUploadErrors.Empty();
        var name = string.IsNullOrWhiteSpace(fileName) ? "report.xlsx" : fileName.Trim();
        if (name.Length > SalesUploadErrors.FileNameMaxLength)
            return SalesUploadErrors.FileNameTooLong(name.Length);

        var upload = new SalesUpload
        {
            Id = SalesUploadId.New(now),
            FileName = name,
            Size = content.LongLength,
            Source = source,
            Status = SalesUploadStatus.Queued,
            Content = content,
        };
        upload.MarkAsCreated(now);
        return upload;
    }

    /// <summary>The background task takes the upload.</summary>
    public DomainResult Start(DateTimeOffset now)
    {
        if (Status != SalesUploadStatus.Queued)
            return SalesUploadErrors.NotQueued();
        Status = SalesUploadStatus.Processing;
        Attempts++;
        StartedAt = now;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    /// <summary>
    /// A job stopped while the upload was «в обробці»: it waits again, or fails after
    /// <see cref="SalesUploadErrors.MaxAttempts"/> starts.
    /// </summary>
    public DomainResult Interrupt(DateTimeOffset now)
    {
        if (Status != SalesUploadStatus.Processing)
            return SalesUploadErrors.NotProcessing();
        if (Attempts >= SalesUploadErrors.MaxAttempts)
            return Fail(SalesUploadErrors.InterruptedTooOften, now);
        Status = SalesUploadStatus.Queued;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    public DomainResult Complete(SalesUploadResult result, DateTimeOffset now)
    {
        if (Status != SalesUploadStatus.Processing)
            return SalesUploadErrors.NotProcessing();
        Status = SalesUploadStatus.Done;
        Result = result;
        Finish(now);
        return DomainResult.Success();
    }

    public DomainResult Fail(string reason, DateTimeOffset now)
    {
        if (Status != SalesUploadStatus.Processing)
            return SalesUploadErrors.NotProcessing();
        Status = SalesUploadStatus.Failed;
        var text = string.IsNullOrWhiteSpace(reason) ? "Невідома помилка." : reason.Trim();
        Error = text.Length <= SalesUploadErrors.ErrorMaxLength ? text : text[..(SalesUploadErrors.ErrorMaxLength - 1)] + "…";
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
