namespace Reports.Domain.NameLinks;

/// <summary>Database identity of a name link.</summary>
public readonly record struct NameLinkId
{
    public long Value { get; }

    private NameLinkId(long value) => Value = value;

    public static NameLinkId FromStorage(long value) => new(value);
}
