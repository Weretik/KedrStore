namespace Reports.Domain.StockMonths.Rows;

/// <summary>Database identity of one movement row.</summary>
public readonly record struct StockRowId
{
    public long Value { get; }

    private StockRowId(long value) => Value = value;

    public static StockRowId FromStorage(long value) => new(value);
}
