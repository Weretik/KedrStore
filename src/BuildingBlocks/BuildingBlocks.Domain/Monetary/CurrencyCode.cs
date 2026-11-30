using BuildingBlocks.Domain.Results;

namespace BuildingBlocks.Domain.Monetary;

/// <summary>
/// A currency the business trades in: hryvnias or US dollars (spec sales/010). The code is the upper-case ISO 4217
/// code; <c>default</c> has no code and is refused wherever money is made.
/// </summary>
public readonly record struct CurrencyCode
{
    public const string UahCode = "UAH";
    public const string UsdCode = "USD";

    public static readonly CurrencyCode Uah = new(UahCode);
    public static readonly CurrencyCode Usd = new(UsdCode);

    private CurrencyCode(string value) => Value = value;

    public string Value { get; }

    /// <summary>The sign people see next to an amount: «₴» or «$».</summary>
    public string Symbol => Value == UsdCode ? "$" : "₴";

    /// <summary>Hryvnias come first wherever amounts of several currencies are listed.</summary>
    public int SortOrder => Value == UsdCode ? 1 : 0;

    public bool IsDefined => Value is not null;

    /// <summary>The code, trimmed and in any case; only UAH and USD are supported.</summary>
    public static DomainResult<CurrencyCode> Create(string? value)
    {
        var code = value?.Trim().ToUpperInvariant();
        return code switch
        {
            null or "" => MoneyErrors.CurrencyRequired(),
            UahCode => Uah,
            UsdCode => Usd,
            _ => MoneyErrors.CurrencyNotSupported(code),
        };
    }

    /// <summary>A code read from the database, which only stores supported codes.</summary>
    public static CurrencyCode FromStorage(string value)
    {
        var created = Create(value);
        created.ThrowIfFailure();
        return created.Value;
    }

    public override string ToString() => Value ?? string.Empty;
}
