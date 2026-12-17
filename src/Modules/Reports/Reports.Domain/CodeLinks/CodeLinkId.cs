namespace Reports.Domain.CodeLinks;

/// <summary>Database identity of a manual code link.</summary>
public readonly record struct CodeLinkId
{
    public long Value { get; }

    private CodeLinkId(long value) => Value = value;

    public static CodeLinkId FromStorage(long value) => new(value);
}
