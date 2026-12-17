using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

/// <summary>The per-code findings S-20 counts once: slow, overbought, underbought, differences in `M`.</summary>
public sealed record SummaryFacts(
    IReadOnlyList<ProductSeries> Slow,
    IReadOnlyList<(ProductSeries Series, Overbought Found)> Overbought,
    IReadOnlyList<(ProductSeries Series, Underbought Found)> Underbought,
    IReadOnlyList<(ProductSeries Series, decimal Difference)> Discrepancies)
{
    public static SummaryFacts Of(StockScope scope)
    {
        var codes = scope.Products.Where(series => !scope.IsToOrder(series)).ToList();
        return new SummaryFacts(
            codes.Where(series => scope.Slow(series) == SlowKind.NoSales).ToList(),
            codes.Select(series => (series, Found: PurchaseRules.FindOverbought(series, scope.Window)))
                .Where(item => item.Found is not null).Select(item => (item.series, item.Found!)).ToList(),
            codes.Select(series => (series, Found: PurchaseRules.FindUnderbought(series, scope.Month, scope.Window)))
                .Where(item => item.Found is not null).Select(item => (item.series, item.Found!)).ToList(),
            scope.Products.Select(series => (series, Difference: DiscrepancyRules.Difference(series, scope.Month)))
                .Where(item => item.Difference is not null).Select(item => (item.series, item.Difference!.Value))
                .ToList());
    }
}

/// <summary>S-20 «що вирішити» and the top 5 lists. Pure.</summary>
public static class SummaryActions
{
    public const int TopRows = 5;
    public const decimal SlowGroupMonths = 6m;

    public static IReadOnlyList<StockSummaryActionDto> Actions(StockScope scope, SummaryFacts facts,
        IReadOnlyList<StockSummaryGroupDto> groups)
    {
        var actions = new List<StockSummaryActionDto>();
        if (groups.FirstOrDefault(group => group.MonthsOfCover is null or > SlowGroupMonths) is { } slowest)
            actions.Add(new StockSummaryActionDto("slowGroup", slowest.Products, null, slowest.StockDollars,
                slowest.Group, null, slowest.MonthsOfCover));
        Add(actions, "overbought", facts.Overbought.Select(item => (item.Series, item.Found.Extra)), scope);
        var slow = facts.Slow.Select(series => (Series: series, Months: StockRules.MonthsWithoutSales(series, scope.Month)))
            .ToList();
        Add(actions, "slowOverYear", slow.Where(item => item.Months >= SlowRules.SellOffMonths)
            .Select(item => (item.Series, scope.Stock(item.Series))), scope);
        Add(actions, "slowMonths", slow.Where(item => item.Months < SlowRules.SellOffMonths)
            .Select(item => (item.Series, scope.Stock(item.Series))), scope);
        Add(actions, "underbought", facts.Underbought.Select(item => (item.Series, item.Found.Lost)), scope);

        var worst = scope.Window
            .Select(k => (Month: scope.Data.Timeline[k],
                Count: scope.Products.Count(series => DiscrepancyRules.Difference(series, k) is not null)))
            .Where(month => month.Count > 0)
            .MaxBy(month => month.Count);
        if (worst.Count > 0)
            actions.Add(new StockSummaryActionDto("discrepancies", worst.Count, null, null, null, worst.Month, null));
        var names = scope.Data.Unresolved;
        if (names.Count > 0)
            actions.Add(new StockSummaryActionDto("namesWithoutCode", names.Count, names.Sum(name => name.Quantity),
                StockRules.Money(names.Sum(name => name.Dollars)), names.MaxBy(name => name.Dollars)?.Name, null, null));
        return actions;
    }

    public static StockSummaryTopsDto Tops(StockScope scope, SummaryFacts facts) =>
        new(Top(scope, facts.Slow.Select(series => (series, scope.Stock(series), scope.Money(series, scope.Stock(series))))
                .OrderByDescending(item => item.Item3)),
            Top(scope, facts.Overbought.Select(item => (item.Series, item.Found.End / item.Found.AverageBefore,
                    scope.Money(item.Series, item.Found.Extra)))
                .OrderByDescending(item => item.Item2)),
            Top(scope, facts.Underbought.Select(item => (item.Series, item.Found.Lost,
                    scope.Money(item.Series, item.Found.Lost)))
                .OrderByDescending(item => item.Item2)),
            Top(scope, facts.Discrepancies.Select(item => (item.Series, item.Difference,
                    scope.Money(item.Series, Math.Abs(item.Difference))))
                .OrderByDescending(item => Math.Abs(item.Item2))));

    private static IReadOnlyList<StockSummaryTopRowDto> Top(StockScope scope,
        IEnumerable<(ProductSeries Series, decimal Value, decimal Dollars)> ordered) =>
        ordered.Take(TopRows)
            .Select(item => new StockSummaryTopRowDto(item.Series.Code, item.Series.Name, item.Series.Group,
                StockRules.One(item.Value), StockRules.Money(item.Dollars)))
            .ToList();

    private static void Add(List<StockSummaryActionDto> actions, string kind,
        IEnumerable<(ProductSeries Series, decimal Pieces)> items, StockScope scope)
    {
        var list = items.ToList();
        if (list.Count == 0)
            return;
        var biggest = list.MaxBy(item => scope.Money(item.Series, item.Pieces));
        actions.Add(new StockSummaryActionDto(kind, list.Count, list.Sum(item => SummaryCalculator.Whole(item.Pieces)),
            StockRules.Money(list.Sum(item => scope.Money(item.Series, item.Pieces))), biggest.Series.Name, null, null));
    }
}
