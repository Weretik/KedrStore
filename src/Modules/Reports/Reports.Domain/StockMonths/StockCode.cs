namespace Reports.Domain.StockMonths;

/// <summary>
/// The 1C code of a product in the movement report (spec reports/003 S-1): digits only, the same number as the Admin
/// product id. Leading zeros are dropped, so «007319» and «7319» are one code.
/// </summary>
public readonly record struct StockCode
{
    public const int MaxLength = 20;

    private StockCode(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<StockCode> Create(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        // A number cell may come as «7319.0» or «7319».
        if (trimmed.EndsWith(".0", StringComparison.Ordinal))
            trimmed = trimmed[..^2];
        if (trimmed.Length is 0 or > MaxLength || !trimmed.All(char.IsAsciiDigit))
            return StockMonthErrors.CodeInvalid(trimmed);
        var value = trimmed.TrimStart('0');
        return new StockCode(value.Length == 0 ? "0" : value);
    }

    public static StockCode FromStorage(string value) => new(value);

    public override string ToString() => Value;
}
