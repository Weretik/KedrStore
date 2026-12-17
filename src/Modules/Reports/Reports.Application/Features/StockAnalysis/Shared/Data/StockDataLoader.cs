namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>
/// The reads every stock analysis query shares (spec reports/003 «Reads and performance»): the stored movement and
/// sales months, every movement row as a projection, the sales grouped in SQL by name key and month, and the manual
/// code links and product name links. No query runs in a loop; nothing is tracked.
/// </summary>
public static class StockDataLoader
{
    public static async Task<StockData> LoadAsync(IReadReportsDbContext db, CancellationToken cancellationToken)
    {
        var stockMonths = await db.StockMonths.AsNoTracking()
            .Select(month => new StockMonthInfo(month.Month, month.PeriodFrom, month.PeriodTo, month.IsPartial))
            .ToListAsync(cancellationToken);
        var salesMonths = (await db.SalesMonths.AsNoTracking()
                .Select(month => new { month.Month, month.PeriodFrom, month.PeriodTo })
                .ToListAsync(cancellationToken))
            .Select(month => new SalesMonthInfo(month.Month,
                ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo).IsWholeMonth))
            .ToList();
        var rows = await db.StockRows.AsNoTracking()
            .Select(row => new StockRowRecord(row.Month, row.Code, row.Name, row.Group, row.Start, row.In, row.Out,
                row.End))
            .ToListAsync(cancellationToken);

        var usd = CurrencyCode.Usd;
        var sales = await db.SalesLines.AsNoTracking()
            .GroupBy(line => new { line.ProductKey, line.Month })
            .Select(group => new SalesNameSum(group.Key.ProductKey, group.Key.Month,
                group.Max(line => line.ProductName)!,
                group.Sum(line => line.Quantity),
                group.Sum(line => line.Currency == usd ? line.Turnover : 0m),
                group.Sum(line => line.Currency == usd ? line.Quantity : 0m)))
            .ToListAsync(cancellationToken);

        var (manual, nameLinks) = await LoadLinksAsync(db, cancellationToken);

        return StockDataBuilder.Build(stockMonths, salesMonths, rows, sales, manual, nameLinks);
    }

    /// <summary>
    /// S-6 alone, for a read that needs only the code of a sales name (001 R-17): the movement names as a projection
    /// (the newest month wins, as <see cref="StockDataBuilder"/>), the manual code links and the product name links.
    /// </summary>
    public static async Task<CodeResolver> LoadResolverAsync(IReadReportsDbContext db,
        CancellationToken cancellationToken)
    {
        var rows = await db.StockRows.AsNoTracking()
            .OrderBy(row => row.Month)
            .Select(row => new { row.Code, row.Name })
            .ToListAsync(cancellationToken);
        var movementNames = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in rows)
            movementNames[CodeResolver.MatchKey(row.Name)] = row.Code;
        var (manual, nameLinks) = await LoadLinksAsync(db, cancellationToken);
        return new CodeResolver(manual, nameLinks, movementNames);
    }

    private static async Task<(Dictionary<string, ManualCode> Manual, Dictionary<string, string> NameLinks)>
        LoadLinksAsync(IReadReportsDbContext db, CancellationToken cancellationToken)
    {
        var manual = await db.CodeLinks.AsNoTracking()
            .ToDictionaryAsync(link => link.NameKey, link => new ManualCode(link.Code, link.NotProduct),
                StringComparer.Ordinal, cancellationToken);
        var product = NameLinkKind.Product;
        var nameLinks = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == product && link.TargetCode != null)
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode!, StringComparer.Ordinal,
                cancellationToken);

        return (manual, nameLinks);
    }
}
