namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>How a sales name got its code (S-6), or why it has none.</summary>
public enum CodeSource
{
    None = 0,
    Manual = 1,
    NameLink = 2,
    Movement = 3,
    NotProduct = 4,
}

/// <summary>A person's decision for a sales name: a code, or «Не товар» (code null).</summary>
public sealed record ManualCode(string? Code, bool NotProduct);

/// <summary>
/// S-6: the 1C code of a sales product name: 1) the manual code link (wins; «Не товар» means none), 2) the product
/// name link to an Admin product (product id = code), 3) the same normalised name in a stored movement month (lower
/// case, single spaces, without a unit in brackets such as «(шт.)»; the newest month wins).
/// </summary>
public sealed class CodeResolver(
    IReadOnlyDictionary<string, ManualCode> manual,
    IReadOnlyDictionary<string, string> nameLinks,
    IReadOnlyDictionary<string, string> movementNames)
{
    /// <summary>The key a movement or sales name is compared by: <see cref="ReportName.KeyOf"/> without the unit.</summary>
    public static string MatchKey(string name) => ReportName.WithoutUnit(ReportName.KeyOf(name));

    /// <param name="key">The sales name key (001 R-3).</param>
    public (string? Code, CodeSource Source) Resolve(string key)
    {
        if (manual.TryGetValue(key, out var decision))
            return decision.NotProduct || decision.Code is null
                ? (null, CodeSource.NotProduct)
                : (decision.Code, CodeSource.Manual);
        if (nameLinks.TryGetValue(key, out var linked))
            return (linked, CodeSource.NameLink);
        return movementNames.TryGetValue(ReportName.WithoutUnit(key), out var code)
            ? (code, CodeSource.Movement)
            : (null, CodeSource.None);
    }
}
