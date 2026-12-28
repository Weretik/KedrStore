namespace Catalog.Domain.Warehouses;

/// <summary>
/// A 1C warehouse (spec catalog/017). 1C owns the name and whether the warehouse exists; the description is ours, and
/// no sync changes it (WS-02).
/// </summary>
public sealed class Warehouse : BaseEntity<WarehouseId>, IAggregateRoot
{
    public const int MaxNameLength = 255;
    public const int MaxDescriptionLength = 500;

    public string Name { get; private set; } = null!;

    /// <summary>What staff wrote about the warehouse; null while nobody did.</summary>
    public string? Description { get; private set; }

    /// <summary>False while 1C does not send the warehouse; the row stays because of the description (WS-03).</summary>
    public bool IsActive { get; private set; }

    /// <summary>When the warehouse list was last read from 1C.</summary>
    public DateTimeOffset SyncedAt { get; private set; }

    /// <summary>When the stock by warehouse was last read from 1C; null before the first run.</summary>
    public DateTimeOffset? StocksSyncedAt { get; private set; }

    private Warehouse() { }

    public static DomainResult<Warehouse> Create(WarehouseId id, string? name, DateTimeOffset syncedAt)
    {
        var warehouse = new Warehouse { Id = id };
        var updated = warehouse.UpdateFromOneC(name, syncedAt);
        return updated.IsFailure ? updated.Error! : warehouse;
    }

    /// <summary>1C sent the warehouse: its name follows and it is active again; the description stays (WS-02).</summary>
    public DomainResult UpdateFromOneC(string? name, DateTimeOffset syncedAt)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxNameLength)
            return WarehouseErrors.NameInvalid();

        Name = trimmed;
        IsActive = true;
        SyncedAt = syncedAt;
        return DomainResult.Success();
    }

    /// <summary>1C no longer sends the warehouse (WS-03).</summary>
    public void Deactivate() => IsActive = false;

    public void MarkStocksSynced(DateTimeOffset syncedAt) => StocksSyncedAt = syncedAt;

    /// <summary>Staff wrote the description; an empty text clears it.</summary>
    public DomainResult Describe(string? description)
    {
        var trimmed = description?.Trim();
        if (trimmed?.Length > MaxDescriptionLength)
            return WarehouseErrors.DescriptionTooLong();

        Description = string.IsNullOrEmpty(trimmed) ? null : trimmed;
        return DomainResult.Success();
    }
}
