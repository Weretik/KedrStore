namespace Reports.Domain.SalesUploads;

/// <summary>
/// Identity of a sales upload: a Guid, because the script on the owner's computer gets it in the answer and asks for
/// the status by it (identifier strategy: public API identifier).
/// </summary>
public readonly record struct SalesUploadId
{
    public Guid Value { get; }

    private SalesUploadId(Guid value) => Value = value;

    public static SalesUploadId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static SalesUploadId FromStorage(Guid value) => new(value);
}
