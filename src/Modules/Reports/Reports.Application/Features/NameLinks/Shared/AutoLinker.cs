using Reports.Application.Abstractions.Directory;

namespace Reports.Application.Features.NameLinks.Shared;

/// <summary>
/// R-7: links each name that has no link yet with the only Admin record whose name has the same key. R-10: for buyers
/// it also looks up again every buyer marked «not in the Admin» and links the one whose client has appeared. Adds or
/// changes the links without saving; the caller saves them with its own changes. Returns how many names of
/// <paramref name="names"/> are still unlinked (a marked buyer counts as decided).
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
        var marked = kind == NameLinkKind.Buyer
            ? await links.ListAsync(new NotInAdminLinksSpec(), cancellationToken)
            : [];
        if (missing.Count == 0 && marked.Count == 0)
            return 0;

        var matcher = new Matcher(await directories.For(kind).ListAllAsync(cancellationToken));
        foreach (var link in marked)
        {
            if (matcher.Find(link.NameKey) is { } target)
                link.LinkFoundClient(target, now);
        }

        var created = Match(kind, missing, matcher, now);
        await links.AddRangeAsync(created, cancellationToken);
        return missing.Count - created.Count;
    }

    /// <summary>
    /// The automatic links for <paramref name="names"/>: the exact key first, then both names without their unit;
    /// a key shared by two records links nothing.
    /// </summary>
    public static IReadOnlyList<NameLink> Match(NameLinkKind kind, IEnumerable<ReportName> names,
        IEnumerable<DirectoryEntry> entries, DateTimeOffset now) => Match(kind, names, new Matcher(entries), now);

    private static List<NameLink> Match(NameLinkKind kind, IEnumerable<ReportName> names, Matcher matcher,
        DateTimeOffset now)
    {
        var created = new List<NameLink>();
        foreach (var name in names)
        {
            if (matcher.Find(name.Key) is not { } target)
                continue;
            var link = NameLink.CreateAutomatic(kind, name, target, now);
            if (link.IsSuccess)
                created.Add(link.Value);
        }

        return created;
    }

    /// <summary>The only Admin record for a name key: the exact key, then both keys without their unit.</summary>
    private sealed class Matcher(IEnumerable<DirectoryEntry> entries)
    {
        private readonly List<DirectoryEntry> _entries = entries.ToList();
        private Dictionary<string, DirectoryEntry>? _byKey;
        private Dictionary<string, DirectoryEntry>? _byKeyWithoutUnit;

        public LinkTarget? Find(string key)
        {
            _byKey ??= UniqueBy(_entries, entry => ReportName.KeyOf(entry.Name));
            _byKeyWithoutUnit ??= UniqueBy(_entries, entry => ReportName.WithoutUnit(ReportName.KeyOf(entry.Name)));
            if (!_byKey.TryGetValue(key, out var entry)
                && !_byKeyWithoutUnit.TryGetValue(ReportName.WithoutUnit(key), out entry))
                return null;
            var target = LinkTarget.Create(entry.Code, entry.Name);
            return target.IsSuccess ? target.Value : null;
        }

        private static Dictionary<string, DirectoryEntry> UniqueBy(IEnumerable<DirectoryEntry> entries,
            Func<DirectoryEntry, string> key) =>
            entries.GroupBy(key)
                .Where(group => group.Key.Length > 0 && group.Count() == 1)
                .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
    }
}
