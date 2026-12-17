namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>Joins the four reads into <see cref="StockData"/> (S-6); pure, so the unit tests cover the joining.</summary>
public static class StockDataBuilder
{
    public static StockData Build(
        IReadOnlyList<StockMonthInfo> stockMonths,
        IReadOnlyList<SalesMonthInfo> salesMonths,
        IReadOnlyList<StockRowRecord> rows,
        IReadOnlyList<SalesNameSum> sales,
        IReadOnlyDictionary<string, ManualCode> manual,
        IReadOnlyDictionary<string, string> nameLinks)
    {
        var months = stockMonths.Select(month => month.Month).Concat(salesMonths.Select(month => month.Month)).ToList();
        var timeline = months.Count == 0
            ? StockTimeline.Empty
            : StockTimeline.Between(months.Min(), months.Max());
        var products = new Dictionary<string, ProductSeries>(StringComparer.Ordinal);
        var movementNames = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var row in rows.OrderBy(row => row.Month))
        {
            var index = timeline.IndexOf(row.Month);
            if (index < 0)
                continue;
            var series = Series(products, row.Code, timeline.Count);
            series.Movement[index] = new MovementCell(row.Start, row.In, row.Out, row.End);
            if (index >= series.NamedAt)
            {
                series.Name = Short(row.Name);
                series.Group = row.Group;
                series.NamedAt = index;
            }

            movementNames[CodeResolver.MatchKey(row.Name)] = row.Code;
        }

        var resolver = new CodeResolver(manual, nameLinks, movementNames);
        var allDollars = new decimal[timeline.Count];
        var unresolved = new Dictionary<string, List<SalesNameSum>>(StringComparer.Ordinal);
        var codeByKey = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var sum in sales.OrderBy(sum => sum.Month))
        {
            var index = timeline.IndexOf(sum.Month);
            if (index < 0)
                continue;
            allDollars[index] += sum.Dollars;
            var (code, source) = resolver.Resolve(sum.Key);
            if (code is null)
            {
                if (source != CodeSource.NotProduct)
                    (unresolved.TryGetValue(sum.Key, out var list) ? list : unresolved[sum.Key] = []).Add(sum);
                continue;
            }

            codeByKey[sum.Key] = code;
            var series = Series(products, code, timeline.Count);
            series.Sold[index] += sum.Quantity;
            series.Dollars[index] += sum.Dollars;
            series.DollarQuantity[index] += sum.DollarQuantity;
            if (series.NamedAt < 0)
                series.Name = Short(sum.Name);
        }

        return new StockData(timeline, stockMonths.OrderBy(month => month.Month).ToList(),
            salesMonths.OrderBy(month => month.Month).ToList(), products, allDollars,
            unresolved.Select(pair => new UnresolvedName(pair.Key, pair.Value[^1].Name,
                    pair.Value.Sum(sum => sum.Quantity), pair.Value.Sum(sum => sum.Dollars),
                    pair.Value.Select(sum => sum.Month).Distinct().Count(), pair.Value.Max(sum => sum.Month)))
                .ToList(),
            codeByKey);
    }

    /// <summary>The name without the unit 1C adds, «… (шт.)».</summary>
    public static string Short(string name)
    {
        var trimmed = name.Trim();
        var key = ReportName.KeyOf(trimmed);
        var without = ReportName.WithoutUnit(key);
        return without.Length == key.Length ? trimmed : trimmed[..trimmed.LastIndexOf('(')].TrimEnd();
    }

    private static ProductSeries Series(Dictionary<string, ProductSeries> products, string code, int months)
    {
        if (!products.TryGetValue(code, out var series))
            products[code] = series = new ProductSeries(code, months);
        return series;
    }
}
