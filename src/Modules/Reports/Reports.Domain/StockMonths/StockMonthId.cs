namespace Reports.Domain.StockMonths;

/// <summary>Database identity of a stored movement month.</summary>
public readonly record struct StockMonthId
{
    public long Value { get; }

    private StockMonthId(long value) => Value = value;

    public static StockMonthId FromStorage(long value) => new(value);
}
