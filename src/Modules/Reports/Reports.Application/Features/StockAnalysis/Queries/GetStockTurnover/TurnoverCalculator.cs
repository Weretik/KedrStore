using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

/// <summary>S-18 «Оборотність» (reference `owner.py`). Pure.</summary>
public static class TurnoverCalculator
{
    public const string NoGroup = "Без групи";
    public const decimal SlowGroupMonths = 3m;

    public static StockTurnoverDto Build(StockScope scope, GetStockTurnoverQuery query)
    {
        var groups = Groups(scope);
        var stock = scope.Products.Sum(series => scope.Money(series, scope.Stock(series)));
        var sales = StockRules.Sum(scope.Data.AllDollars, scope.Month - 11, scope.Month) / 12m;
        var months = StockRules.Cover(stock, sales);
        var store = new TurnoverStoreDto(StockRules.Money(stock), StockRules.Money(sales), StockRules.One(months),
            months is { } value ? Math.Round(value * StockRules.DaysPerMonth, MidpointRounding.AwayFromZero) : null);
        var slow = groups.Where(group => group.MonthsOfCover is null or > SlowGroupMonths).ToList();
        var slowest = groups.Where(group => group.MonthsOfCover is not null).MaxBy(group => group.MonthsOfCover);

        var chosen = groups.Where(group => InsightNames.Matches(query.Search, group.Group, null)).ToList();
        return new StockTurnoverDto(scope.MonthDate, scope.WindowMonths, store,
            new TurnoverSlowGroupsDto(slow.Count, StockRules.Money(slow.Sum(group => group.StockDollars))), slowest,
            query.Page, query.PageSize, chosen.Count, InsightPaging.Page(chosen, query.Page, query.PageSize));
    }

    /// <summary>Every group with stock or sales, the longest cover first (stock without sales before all).</summary>
    public static IReadOnlyList<TurnoverGroupDto> Groups(StockScope scope) =>
        scope.Products.GroupBy(series => series.Group ?? NoGroup)
            .Select(group => Group(scope, group.Key, group.ToList()))
            .Where(group => group.StockDollars > 0 || group.SalesPerMonth > 0)
            .OrderByDescending(group => group.MonthsOfCover ?? decimal.MaxValue)
            .ThenByDescending(group => group.StockDollars)
            .ToList();

    private static TurnoverGroupDto Group(StockScope scope, string name, IReadOnlyList<ProductSeries> codes)
    {
        var m = scope.Month;
        var stock = codes.Sum(series => scope.Money(series, scope.Stock(series)));
        var sales = codes.Sum(series => StockRules.Sum(series.Dollars, m - 11, m)) / 12m;
        var slow = codes.Where(series => scope.Slow(series) == SlowKind.NoSales)
            .Sum(series => scope.Money(series, scope.Stock(series)));
        var trend = scope.Window.Select(k =>
            {
                var end = codes.Sum(series => scope.Money(series, Math.Max(0m, series.Movement[k]?.End ?? 0m)));
                var sold = codes.Sum(series => series.Dollars[k]);
                return StockRules.One(StockRules.Cover(end, sold));
            })
            .ToList();
        var cover = sales > 0 ? StockRules.One(stock / sales) : (decimal?)null;
        return new TurnoverGroupDto(name, codes.Count, StockRules.Money(stock), StockRules.Money(sales), cover,
            StockRules.Money(slow), trend);
    }
}
