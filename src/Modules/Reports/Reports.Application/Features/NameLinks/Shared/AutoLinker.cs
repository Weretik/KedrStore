namespace Reports.Application.Features.NameLinks.Shared;

/// <summary>
/// R-7: links each name that has no link yet with the only Admin record whose name has the same key. Adds the links
/// without saving; the caller saves them with its own changes. Returns how many names are still unlinked.
/// </summary>
public sealed class AutoLinker(
    IReadReportsDbContext db,
    IReportsRepository<NameLink> links,
    NameDirectories directories)
{
    public async Task<int> LinkAsync(NameLinkKind kind, IReadOnlyCollection<ReportName> names, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var keys = names.Select(name => name.Key).Distinct().ToArray();
        var linked = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && keys.Contains(link.NameKey))
            .Select(link => link.NameKey)
            .ToListAsync(cancellationToken);
        var linkedKeys = linked.ToHashSet(StringComparer.Ordinal);
        var missing = names.Where(name => !linkedKeys.Contains(name.Key)).DistinctBy(name => name.Key).ToList();
        if (missing.Count == 0)
            return 0;

        var entries = await directories.For(kind).ListAllAsync(cancellationToken);
        var created = Match(kind, missing, entries, now);
        await links.AddRangeAsync(created, cancellationToken);
        return missing.Count - created.Count;
    }

    /// <summary>
    /// The automatic links for <paramref name="names"/>: the exact key first, then both names without their unit;
    /// a key shared by two records links nothing.
    /// </summary>
    public static IReadOnlyList<NameLink> Match(NameLinkKind kind, IEnumerable<ReportName> names,
        IEnumerable<Abstractions.Directory.DirectoryEntry> entries, DateTimeOffset now)
    {
        var list = entries.ToList();
        var byKey = UniqueBy(list, entry => ReportName.KeyOf(entry.Name));
        var byKeyWithoutUnit = UniqueBy(list, entry => ReportName.WithoutUnit(ReportName.KeyOf(entry.Name)));

        var created = new List<NameLink>();
        foreach (var name in names)
        {
            if (!byKey.TryGetValue(name.Key, out var entry)
                && !byKeyWithoutUnit.TryGetValue(ReportName.WithoutUnit(name.Key), out entry))
                continue;
            var target = LinkTarget.Create(entry.Code, entry.Name);
            if (target.IsFailure)
                continue;
            var link = NameLink.CreateAutomatic(kind, name, target.Value, now);
            if (link.IsSuccess)
                created.Add(link.Value);
        }

        return created;
    }

    private static Dictionary<string, Abstractions.Directory.DirectoryEntry> UniqueBy(
        IEnumerable<Abstractions.Directory.DirectoryEntry> entries,
        Func<Abstractions.Directory.DirectoryEntry, string> key) =>
        entries.GroupBy(key)
            .Where(group => group.Key.Length > 0 && group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
}
