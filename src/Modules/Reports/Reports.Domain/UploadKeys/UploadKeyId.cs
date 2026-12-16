namespace Reports.Domain.UploadKeys;

/// <summary>Database identity of an upload key.</summary>
public readonly record struct UploadKeyId
{
    public long Value { get; }

    private UploadKeyId(long value) => Value = value;

    public static UploadKeyId FromStorage(long value) => new(value);
}
