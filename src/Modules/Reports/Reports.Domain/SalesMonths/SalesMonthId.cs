namespace Reports.Domain.SalesMonths;

/// <summary>Database identity of an uploaded month.</summary>
public readonly record struct SalesMonthId
{
    public long Value { get; }

    private SalesMonthId(long value) => Value = value;

    public static SalesMonthId FromStorage(long value) => new(value);
}
