using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Input;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

/// <summary>«Закупки» (S-11, S-13, S-14; reference `final.py`, `metrics2.py`). Pure.</summary>
public static class PurchasesCalculator
{
    public static StockPurchasesDto Build(StockScope scope, GetStockPurchasesQuery query)
    {
        var toOrder = scope.Products.Where(scope.IsToOrder).ToList();
        var regular = scope.Products.Where(series => !scope.IsToOrder(series)).ToList();
        var over = regular.Select(series => (Series: series, Event: PurchaseRules.FindOverbought(series, scope.Window)))
            .Where(item => item.Event is not null)
            .Select(item => Over(scope, item.Series, item.Event!))
            .OrderByDescending(row => row.ExtraDollars).ThenByDescending(row => row.Extra)
            .ToList();
        var under = regular
            .Select(series => (Series: series, Lost: PurchaseRules.FindUnderbought(series, scope.Month, scope.Window)))
            .Where(item => item.Lost is not null)
            .Select(item => Under(scope, item.Series, item.Lost!))
            .OrderByDescending(row => row.LostDollars).ThenByDescending(row => row.Lost)
            .ToList();
        var ordered = toOrder.Select(series => ToOrder(scope, series))
            .OrderByDescending(row => row.Dollars).ThenByDescending(row => row.OutTotal)
            .ToList();

        var cards = new PurchaseCardsDto(
            new PurchaseCountDto(over.Count, over.Sum(row => row.Extra), StockRules.Money(over.Sum(row => row.ExtraDollars))),
            new PurchaseCountDto(under.Count, under.Sum(row => row.Lost), StockRules.Money(under.Sum(row => row.LostDollars))),
            new PurchaseCountDto(ordered.Count, ordered.Sum(row => row.OutTotal), StockRules.Money(ordered.Sum(row => row.Dollars))));

        bool Keep(string code) => StockFilter.Matches(query, scope.Data.Products[code]);
        return query.Kind switch
        {
            PurchaseKind.Under => Page(scope, query, cards, under.Where(row => Keep(row.Code)).ToList()),
            PurchaseKind.ToOrder => Page(scope, query, cards, ordered.Where(row => Keep(row.Code)).ToList()),
            _ => Page(scope, query, cards, over.Where(row => Keep(row.Code)).ToList()),
        };
    }

    private static StockPurchasesDto Page<T>(StockScope scope, GetStockPurchasesQuery query, PurchaseCardsDto cards,
        IReadOnlyList<T> rows)
    {
        // Only the chosen kind's list is filled; the casts leave the other two null.
        var page = StockFilter.Page(rows, query);
        return new StockPurchasesDto(scope.MonthDate, scope.WindowMonths, cards, query.Page, query.PageSize, rows.Count,
            page as IReadOnlyList<OverboughtRowDto>, page as IReadOnlyList<UnderboughtRowDto>,
            page as IReadOnlyList<ToOrderRowDto>);
    }

    private static OverboughtRowDto Over(StockScope scope, ProductSeries series, Overbought found) =>
        new(series.Code, series.Name, series.Group, scope.Data.Timeline[found.Month], found.Incoming,
            StockRules.One(found.AverageBefore), found.End, StockRules.One(found.End / found.AverageBefore),
            Math.Round(found.Extra, MidpointRounding.AwayFromZero), StockRules.Money(scope.Money(series, found.Extra)),
            found.NextBatch);

    private static UnderboughtRowDto Under(StockScope scope, ProductSeries series, Underbought found) =>
        new(series.Code, series.Name, series.Group, found.ZeroMonths.Select(k => scope.Data.Timeline[k]).ToList(),
            scope.Window.Select(k => series.Movement[k]?.End).ToList(), StockRules.One(found.Average),
            Math.Round(found.Lost, MidpointRounding.AwayFromZero), StockRules.Money(scope.Money(series, found.Lost)),
            Math.Round(found.Median, MidpointRounding.AwayFromZero), StockRules.One(found.Median));

    private static ToOrderRowDto ToOrder(StockScope scope, ProductSeries series)
    {
        var cells = scope.Window.Select(k => series.Movement[k]).ToList();
        return new ToOrderRowDto(series.Code, series.Name, series.Group, cells.Select(cell => cell?.Out).ToList(),
            cells.Sum(cell => cell?.Out ?? 0m), cells.Count(cell => cell is { } c && (c.In > 0 || c.Out > 0)),
            scope.Window.Count, StockRules.Money(scope.Window.Sum(k => series.Dollars[k])));
    }
}
