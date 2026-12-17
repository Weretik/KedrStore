using BuildingBlocks.Application.Text;

namespace Reports.Application.Features.Insights.Shared;

/// <summary>Spec reports/002 I-3: the Admin codes of the names a report shows, and the search over name and code.</summary>
public static class InsightNames
{
    public const int SearchMaxLength = 200;

    /// <summary>Every word of <paramref name="search"/> is in the name or the code, case ignored; blank matches all.</summary>
    public static bool Matches(string? search, string name, string? code) =>
        SearchWords.Words(search).All(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)
                                              || (code?.Contains(word, StringComparison.OrdinalIgnoreCase) ?? false));

    /// <summary>The linked Admin code by name key for the <paramref name="keys"/> of one kind; one read.</summary>
    public static async Task<IReadOnlyDictionary<string, string>> CodesAsync(IReadReportsDbContext db,
        NameLinkKind kind, IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        if (keys.Count == 0)
            return new Dictionary<string, string>();
        var wanted = keys.ToArray();
        return await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && wanted.Contains(link.NameKey) && link.TargetCode != null)
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode!, cancellationToken);
    }

    /// <summary>The name of the newest month among a key's sums (a name may be written differently over time).</summary>
    public static string Latest(IEnumerable<KeyMonthSum> sums) =>
        sums.OrderByDescending(sum => sum.Month).ThenBy(sum => sum.Name, StringComparer.Ordinal).First().Name;
}
