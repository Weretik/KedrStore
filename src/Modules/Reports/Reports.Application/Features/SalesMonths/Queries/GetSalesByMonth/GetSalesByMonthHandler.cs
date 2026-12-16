using BuildingBlocks.Application.Text;

namespace Reports.Application.Features.SalesMonths.Queries.GetSalesByMonth;

/// <summary>R-5: pages products in SQL, then reads their sums by month and currency for that page only.</summary>
public sealed class GetSalesByMonthHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesByMonthQuery, Result<SalesByMonthDto>>
{
    public async ValueTask<Result<SalesByMonthDto>> Handle(GetSalesByMonthQuery query,
        CancellationToken cancellationToken)
    {
        var lines = db.SalesLines.AsNoTracking();
        // Database rules: every word must match. The key is already lower case, so LIKE with a lower-case pattern
        // finds any case, and a trigram index serves it.
        foreach (var pattern in SearchWords.Patterns(ReportName.KeyOf(query.Product)))
            lines = lines.Where(line => EF.Functions.Like(line.ProductKey, pattern, SearchWords.EscapeCharacter));
        var buyerKey = ReportName.KeyOf(query.BuyerKey);
        if (buyerKey.Length > 0)
            lines = lines.Where(line => line.BuyerKey == buyerKey);

        var months = await db.SalesMonths.AsNoTracking().OrderBy(month => month.Month)
            .Select(month => month.Month).ToListAsync(cancellationToken);
        var total = await lines.Select(line => line.ProductKey).Distinct().CountAsync(cancellationToken);
        // Ordering only: the page goes by the plain sum of turnover, whatever its currency.
        var page = await lines
            .GroupBy(line => line.ProductKey)
            .Select(group => new
            {
                Key = group.Key,
                Name = group.Max(line => line.ProductName)!,
                Turnover = group.Sum(line => line.Turnover),
            })
            .OrderByDescending(row => row.Turnover).ThenBy(row => row.Key)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var keys = page.Select(row => row.Key).ToArray();
        var cells = await lines
            .Where(line => keys.Contains(line.ProductKey))
            .GroupBy(line => new { line.ProductKey, line.Month, line.Currency })
            .Select(group => new
            {
                group.Key.ProductKey,
                group.Key.Month,
                group.Key.Currency,
                Quantity = group.Sum(line => line.Quantity),
                Turnover = group.Sum(line => line.Turnover),
            })
            .ToListAsync(cancellationToken);
        // R-11: the chart sums every product the filters keep, one row per month and currency, in SQL.
        var totals = await lines
            .GroupBy(line => new { line.Month, line.Currency })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.Currency,
                Quantity = group.Sum(line => line.Quantity),
                Turnover = group.Sum(line => line.Turnover),
            })
            .ToListAsync(cancellationToken);
        var codes = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == NameLinkKind.Product && keys.Contains(link.NameKey) && link.TargetCode != null)
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode, cancellationToken);

        var rows = page.Select(row => Row(row.Key, row.Name, codes.GetValueOrDefault(row.Key),
            cells.Where(cell => cell.ProductKey == row.Key)
                .Select(cell => new SalesCell(cell.Month, cell.Currency.Value, cell.Quantity, cell.Turnover))
                .ToList())).ToList();
        var monthTotals = ByMonth(totals
            .Select(cell => new SalesCell(cell.Month, cell.Currency.Value, cell.Quantity, cell.Turnover)).ToList());
        return Result.Success(new SalesByMonthDto(months, rows, query.Page, query.PageSize, total, monthTotals));
    }

    private static ProductSalesRowDto Row(string key, string name, string? code, IReadOnlyList<SalesCell> cells) => new(
        key,
        name,
        code,
        ByMonth(cells),
        cells.Sum(cell => cell.Quantity),
        Amounts(cells));

    private static IReadOnlyList<MonthSalesDto> ByMonth(IEnumerable<SalesCell> cells) => cells
        .GroupBy(cell => cell.Month).OrderBy(group => group.Key)
        .Select(group => new MonthSalesDto(group.Key, group.Sum(cell => cell.Quantity), Amounts(group)))
        .ToList();

    private static IReadOnlyList<CurrencyAmountDto> Amounts(IEnumerable<SalesCell> cells) => cells
        .GroupBy(cell => cell.Currency)
        .OrderBy(group => group.Key == CurrencyCode.UsdCode ? 1 : 0)
        .Select(group => new CurrencyAmountDto(group.Key, group.Sum(cell => cell.Turnover)))
        .ToList();

    private sealed record SalesCell(DateOnly Month, string Currency, decimal Quantity, decimal Turnover);
}
