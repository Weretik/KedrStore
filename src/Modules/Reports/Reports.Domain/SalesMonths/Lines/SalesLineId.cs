namespace Reports.Domain.SalesMonths.Lines;

/// <summary>Database identity of one report line.</summary>
public readonly record struct SalesLineId
{
    public long Value { get; }

    private SalesLineId(long value) => Value = value;

    public static SalesLineId FromStorage(long value) => new(value);
}
