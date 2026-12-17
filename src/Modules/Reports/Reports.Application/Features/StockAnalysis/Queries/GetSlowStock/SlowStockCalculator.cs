using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Input;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

/// <summary>S-12 «Залежі» (reference `final.py`): cards, trend and rows. Pure.</summary>
public static class SlowStockCalculator
{
    public const int SeriesMonths = 24;

    public static SlowStockDto Build(StockScope scope, GetSlowStockQuery query)
    {
        var slow = scope.Products
            .Select(series => (Series: series, Kind: scope.Slow(series)))
            .Where(item => item.Kind != SlowKind.None)
            .Select(item => (item.Series, item.Kind, Without: StockRules.MonthsWithoutSales(item.Series, scope.Month)))
            .ToList();
        var noSales = slow.Where(item => item.Kind == SlowKind.NoSales).ToList();
        var cards = new SlowCardsDto(
            Count(scope, noSales.Select(item => item.Series)),
            Count(scope, noSales.Where(item => item.Without >= 6).Select(item => item.Series)),
            Count(scope, noSales.Where(item => item.Without >= 12).Select(item => item.Series)),
            Count(scope, slow.Where(item => item.Kind == SlowKind.OverYear).Select(item => item.Series)));

        var trend = Trend(scope);
        var rows = (query.Mode == SlowMode.OverYear
                ? slow.Where(item => item.Kind == SlowKind.OverYear)
                : noSales.Where(item => item.Without >= query.MinMonths))
            .Where(item => StockFilter.Matches(query, item.Series))
            .Select(item => Row(scope, item.Series, item.Kind, item.Without))
            .OrderByDescending(row => row.Dollars).ThenByDescending(row => row.Stock)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();

        return new SlowStockDto(scope.MonthDate, scope.WindowMonths, scope.MonthsUpTo(SeriesMonths), cards, trend,
            trend.Count == 0 ? 0m : StockRules.Money(trend.Average(item => item.Dollars)),
            query.Page, query.PageSize, rows.Count, StockFilter.Page(rows, query));
    }

    /// <summary>For each window month the stock money (prices of <c>M</c>) and codes with no sale in 3 months.</summary>
    public static IReadOnlyList<SlowTrendDto> Trend(StockScope scope) =>
        scope.Window.Select(k =>
            {
                var codes = scope.Products.Where(series => !scope.IsToOrder(series) && SlowRules.IsSlowAt(series, k))
                    .ToList();
                return new SlowTrendDto(scope.Data.Timeline[k],
                    StockRules.Money(codes.Sum(series => scope.Money(series, series.Movement[k]!.Value.End))),
                    codes.Count);
            })
            .ToList();

    public static SlowCountDto Count(StockScope scope, IEnumerable<ProductSeries> codes)
    {
        var list = codes.ToList();
        return new SlowCountDto(list.Count, list.Sum(scope.Stock),
            StockRules.Money(list.Sum(series => scope.Money(series, scope.Stock(series)))));
    }

    private static SlowRowDto Row(StockScope scope, ProductSeries series, SlowKind kind, int without)
    {
        var m = scope.Month;
        var stock = scope.Stock(series);
        var average = scope.Average(series);
        var lastSale = StockRules.LastSale(series, m);
        var incoming = StockRules.LastIncoming(series, m);
        var timeline = scope.Data.Timeline;
        var action = kind == SlowKind.OverYear ? "doNotBuy" : without >= SlowRules.SellOffMonths ? "sellOff" : "offer";
        return new SlowRowDto(series.Code, series.Name, series.Group, stock,
            StockRules.Money(scope.Money(series, stock)), scope.RoundedPrice(series),
            lastSale is { } sale ? timeline[sale] : null, without, StockRules.One(average),
            StockRules.One(StockRules.Cover(stock, average)),
            incoming is { } batch ? timeline[batch.Month] : null, incoming?.Quantity,
            SlowRules.IncomingWithoutSales(series, m), action,
            StockRules.Last(series.Sold, m, SeriesMonths), StockRules.One(scope.Median(series)));
    }
}
