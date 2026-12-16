using BuildingBlocks.Application.Text;

namespace Reports.Application.Features.NameLinks.Queries.GetNameLinks;

/// <summary>R-8: names grouped from the report lines in SQL, the most used first, with their links for the page.</summary>
public sealed class GetNameLinksHandler(IReadReportsDbContext db)
    : IQueryHandler<GetNameLinksQuery, Result<NameLinksPageDto>>
{
    public async ValueTask<Result<NameLinksPageDto>> Handle(GetNameLinksQuery query,
        CancellationToken cancellationToken)
    {
        var lines = db.SalesLines.AsNoTracking();
        var names = query.Kind == NameLinkKind.Product
            ? lines.Select(line => new { Key = line.ProductKey, Name = line.ProductName })
            : lines.Select(line => new { Key = line.BuyerKey, Name = line.BuyerName });
        // The key is lower case: LIKE with a lower-case pattern ignores case; trigram indexes serve it.
        foreach (var pattern in SearchWords.Patterns(ReportName.KeyOf(query.Search)))
            names = names.Where(name => EF.Functions.Like(name.Key, pattern, SearchWords.EscapeCharacter));

        var kind = query.Kind;
        var grouped = names
            .GroupBy(name => name.Key)
            .Select(group => new { Key = group.Key, Name = group.Max(name => name.Name)!, Lines = group.Count() });
        if (query.OnlyUnlinked)
            grouped = grouped.Where(group => !db.NameLinks.Any(link => link.Kind == kind && link.NameKey == group.Key));

        var total = await grouped.CountAsync(cancellationToken);
        var page = await grouped
            .OrderByDescending(group => group.Lines).ThenBy(group => group.Key)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var keys = page.Select(row => row.Key).ToArray();
        var links = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && keys.Contains(link.NameKey))
            .Select(link => new { link.NameKey, link.TargetCode, link.TargetName, link.IsManual, link.NotInAdmin })
            .ToDictionaryAsync(link => link.NameKey, cancellationToken);

        var items = page.Select(row => links.TryGetValue(row.Key, out var link)
                ? new NameLinkRowDto(row.Key, row.Name, row.Lines, link.TargetCode, link.TargetName, link.IsManual,
                    link.NotInAdmin)
                : new NameLinkRowDto(row.Key, row.Name, row.Lines, null, null, false, false))
            .ToList();
        return Result.Success(new NameLinksPageDto(items, query.Page, query.PageSize, total));
    }
}
