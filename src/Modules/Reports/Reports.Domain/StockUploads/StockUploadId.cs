namespace Reports.Domain.StockUploads;

/// <summary>Identity of a movement upload: a Guid v7, because the admin page polls the status by it.</summary>
public readonly record struct StockUploadId
{
    public Guid Value { get; }

    private StockUploadId(Guid value) => Value = value;

    public static StockUploadId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static StockUploadId FromStorage(Guid value) => new(value);
}
