namespace Reports.Application.Features.CodeLinks.Shared;

/// <summary>
/// S-8: how alike two product names are. Words are split on spaces, `-`, `(`, `)` and `,` (lower case, the unit in
/// brackets ignored); the score is 2 × the longest common subsequence ÷ both lengths, as a whole percent (the
/// reference `match.py` uses Python's similar ratio).
/// </summary>
public static class NameSimilarity
{
    private static readonly char[] Separators = [' ', '\t', '-', '(', ')', ','];

    /// <summary>The name the matching compares: the key without the unit (001 R-7).</summary>
    public static string Normalize(string name) => ReportName.WithoutUnit(ReportName.KeyOf(name));

    public static IReadOnlyList<string> Words(string name) =>
        Normalize(name).Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.Trim('.'))
            .Where(word => word.Length > 0)
            .ToList();

    /// <summary>0–100: 100 for the same normalised name.</summary>
    public static int Score(string first, string second)
    {
        var a = Normalize(first);
        var b = Normalize(second);
        if (a.Length + b.Length == 0)
            return 100;
        return (int)Math.Round(200m * CommonLength(a, b) / (a.Length + b.Length), MidpointRounding.AwayFromZero);
    }

    private static int CommonLength(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
                current[j] = a[i - 1] == b[j - 1] ? previous[j - 1] + 1 : Math.Max(previous[j], current[j - 1]);
            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}
