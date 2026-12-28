namespace Sales.Domain.Employees;

/// <summary>Identity of a 1C employee: the 1C code, which is text («U428», «АндрПрих») and differs by letter case.</summary>
public readonly record struct OneCEmployeeId : IComparable<OneCEmployeeId>
{
    public const int MaxLength = 100;

    public string Value { get; }

    private OneCEmployeeId(string value) => Value = value;

    public static DomainResult<OneCEmployeeId> Create(string? value)
    {
        var code = value?.Trim();
        return string.IsNullOrEmpty(code) || code.Length > MaxLength
            ? OneCEmployeeErrors.IdInvalid()
            : new OneCEmployeeId(code);
    }

    public static OneCEmployeeId FromStorage(string value) => new(value);

    public int CompareTo(OneCEmployeeId other) => string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}
