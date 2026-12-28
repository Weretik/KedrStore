namespace Catalog.Domain.Warehouses;

/// <summary>Identity of a warehouse: its 1C code as text, with the leading zeroes 1C sends («000000003»).</summary>
public readonly record struct WarehouseId : IComparable<WarehouseId>
{
    public const int MaxLength = 50;

    public string Value { get; }

    private WarehouseId(string value) => Value = value;

    public static DomainResult<WarehouseId> Create(string? value)
    {
        var code = value?.Trim();
        return string.IsNullOrEmpty(code) || code.Length > MaxLength
            ? WarehouseErrors.IdInvalid()
            : new WarehouseId(code);
    }

    public static WarehouseId FromStorage(string value) => new(value);

    public int CompareTo(WarehouseId other) => string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}
