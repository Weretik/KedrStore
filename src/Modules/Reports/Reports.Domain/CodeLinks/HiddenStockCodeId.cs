namespace Reports.Domain.CodeLinks;

/// <summary>Database identity of a code marked «Не потрібен».</summary>
public readonly record struct HiddenStockCodeId
{
    public long Value { get; }

    private HiddenStockCodeId(long value) => Value = value;

    public static HiddenStockCodeId FromStorage(long value) => new(value);
}
