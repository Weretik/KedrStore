namespace Reports.Domain.Names;

/// <summary>
/// A product or buyer name as the 1C report writes it, with the key it is compared by (spec reports/001 R-3): lower
/// case, trimmed, every run of white space made one space. The text keeps the report's spelling, trimmed.
/// </summary>
public readonly record struct ReportName
{
    public const int MaxLength = 300;
    private const int MaxUnitLength = 8;

    private ReportName(string text, string key)
    {
        Text = text;
        Key = key;
    }

    public string Text { get; }
    public string Key { get; }

    public static DomainResult<ReportName> Create(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return ReportNameErrors.Required();
        if (trimmed.Length > MaxLength)
            return ReportNameErrors.TooLong(trimmed.Length);
        return new ReportName(trimmed, KeyOf(trimmed));
    }

    /// <summary>The comparison key of any name, also of names that come from the Admin products or clients.</summary>
    public static string KeyOf(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words).ToLowerInvariant();
    }

    /// <summary>
    /// The key without a unit in brackets at the end, such as «(шт.)» or «(пара)», that the 1C report adds to product
    /// names and Admin names may not have (also when written twice); a longer bracket is part of the name and stays.
    /// </summary>
    public static string WithoutUnit(string key)
    {
        // 1C sometimes writes the unit twice, «… (шт.) (шт.)»: drop every short bracket at the end.
        while (key.EndsWith(')'))
        {
            var open = key.LastIndexOf('(');
            if (open <= 0 || key.Length - open - 2 > MaxUnitLength)
                return key;
            key = key[..open].TrimEnd();
        }
        return key;
    }

    public static ReportName FromStorage(string text, string key) => new(text, key);

    public override string ToString() => Text;
}
