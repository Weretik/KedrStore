using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

/// <summary>S-20 «Склад: підсумок»: tiles, the window series and the groups (reference `owner.py`). Pure.</summary>
public static class SummaryCalculator
{
    public const string NoGroup = "Без групи";
    public const int TopGroups = 5;

    public static StockSummaryDto Build(StockScope scope)
    {
        var facts = SummaryFacts.Of(scope);
        var groups = Groups(scope);
        var stock = scope.Products.Sum(series => scope.Money(series, scope.Stock(series)));
        var sales = StockRules.Sum(scope.Data.AllDollars, scope.Month - 11, scope.Month) / 12m;
        var tiles = new StockSummaryTilesDto(StockTile(scope), SlowTile(scope, facts),
            Count(facts.Underbought.Count, facts.Underbought.Sum(item => Whole(item.Found.Lost)),
                facts.Underbought.Sum(item => scope.Money(item.Series, item.Found.Lost))),
            Count(facts.Overbought.Count, facts.Overbought.Sum(item => Whole(item.Found.Extra)),
                facts.Overbought.Sum(item => scope.Money(item.Series, item.Found.Extra))));
        return new StockSummaryDto(scope.MonthDate, scope.WindowMonths, tiles, Series(scope),
            groups.Take(TopGroups).ToList(), StockRules.One(StockRules.Cover(stock, sales)),
            SummaryActions.Actions(scope, facts, groups), SummaryActions.Tops(scope, facts));
    }

    /// <summary>The stock money at the end of window month <paramref name="k"/> (price at `M`).</summary>
    public static decimal StockDollarsAt(StockScope scope, int k) =>
        scope.Products.Sum(series => scope.Money(series, Math.Max(0m, series.Movement[k]?.End ?? 0m)));

    /// <summary>Every group with stock, the longest cover first (stock without sales before all).</summary>
    public static IReadOnlyList<StockSummaryGroupDto> Groups(StockScope scope) =>
        scope.Products.GroupBy(series => series.Group ?? NoGroup)
            .Select(group =>
            {
                var stock = group.Sum(series => scope.Money(series, scope.Stock(series)));
                var sales = group.Sum(series => StockRules.Sum(series.Dollars, scope.Month - 11, scope.Month)) / 12m;
                return new StockSummaryGroupDto(group.Key, group.Count(), StockRules.Money(stock),
                    StockRules.One(StockRules.Cover(stock, sales)));
            })
            .Where(group => group.StockDollars > 0)
            .OrderByDescending(group => group.MonthsOfCover ?? decimal.MaxValue)
            .ThenByDescending(group => group.StockDollars)
            .ToList();

    private static StockSummaryStockDto StockTile(StockScope scope)
    {
        var dollars = StockDollarsAt(scope, scope.Month);
        var pieces = scope.Products.Sum(scope.Stock);
        var previous = Previous(scope);
        return new StockSummaryStockDto(StockRules.Money(dollars), pieces,
            previous is { } k ? StockRules.Change(dollars, StockDollarsAt(scope, k)) : null,
            scope.Window[0] == scope.Month ? null : StockRules.Change(dollars, StockDollarsAt(scope, scope.Window[0])));
    }

    private static StockSummarySlowDto SlowTile(StockScope scope, SummaryFacts facts)
    {
        var dollars = facts.Slow.Sum(series => scope.Money(series, scope.Stock(series)));
        var byMonth = scope.Window.Select(k => SlowDollarsAt(scope, k)).ToList();
        var previous = Previous(scope);
        return new StockSummarySlowDto(facts.Slow.Count, StockRules.Money(dollars),
            previous is { } k ? StockRules.Change(dollars, SlowDollarsAt(scope, k)) : null,
            dollars > 0 && byMonth.All(month => month <= dollars));
    }

    private static decimal SlowDollarsAt(StockScope scope, int k) =>
        scope.Products.Where(series => !scope.IsToOrder(series) && SlowRules.IsSlowAt(series, k))
            .Sum(series => scope.Money(series, series.Movement[k]?.End ?? 0m));

    private static IReadOnlyList<StockSummaryPointDto> Series(StockScope scope)
    {
        var points = scope.Window.Select(k => (Month: scope.Data.Timeline[k], Stock: StockDollarsAt(scope, k),
            Sales: scope.Data.AllDollars[k])).ToList();
        var first = points[0];
        return points.Select(point => new StockSummaryPointDto(point.Month, StockRules.Money(point.Stock),
                StockRules.Money(point.Sales), Percent(point.Stock, first.Stock), Percent(point.Sales, first.Sales)))
            .ToList();
    }

    private static int? Previous(StockScope scope) =>
        scope.Window.Count > 1 ? scope.Window[^2] : null;

    private static decimal? Percent(decimal value, decimal first) =>
        first == 0 ? null : StockRules.One(value / first * 100m);

    /// <summary>Pieces as the purchase lists show them: whole, half away from zero.</summary>
    public static decimal Whole(decimal pieces) => Math.Round(pieces, MidpointRounding.AwayFromZero);

    private static StockSummaryCountDto Count(int count, decimal pieces, decimal dollars) =>
        new(count, pieces, StockRules.Money(dollars));
}
