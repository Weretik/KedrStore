using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Input;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

/// <summary>S-17 «Що закупити» (reference `final.py`). Pure.</summary>
public static class ForecastCalculator
{
    public const int ForecastMonths = 3;

    /// <summary>The reference forecasts only codes that sell at least this many a month.</summary>
    public const decimal MinAverage = 3m;

    public static StockForecastDto Build(StockScope scope, GetStockForecastQuery query)
    {
        var data = scope.Data;
        var target = scope.MonthDate.AddMonths(1);
        if (query.Month is { } asked)
            target = StockTimeline.First(asked);
        var newest = data.NewestStockMonth!;
        var now = data.Timeline.IndexOf(newest.Month);
        var season = SeasonIndex.Build(data);
        var lastYear = data.Timeline.IndexOf(target.AddMonths(-12));

        var toOrder = scope.Products.Where(scope.IsToOrder).ToList();
        var slow = scope.Products.Where(series => scope.Slow(series) == SlowKind.NoSales).ToList();
        var rows = scope.Products
            .Where(series => !scope.IsToOrder(series) && scope.Slow(series) != SlowKind.NoSales)
            .Select(series => Row(scope, series, target, now, lastYear, season.Index, query.Cover))
            .OfType<ForecastRowDto>()
            .OrderByDescending(row => row.BuyDollars).ThenByDescending(row => row.Buy)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();

        var cards = new ForecastCardsDto(rows.Count, rows.Sum(row => row.Buy),
            StockRules.Money(rows.Sum(row => row.BuyDollars)), StockRules.One((season.Index[target.Month - 1] - 1m) * 100m),
            toOrder.Count, slow.Count);
        var chosen = rows.Where(row => StockFilter.Matches(query, data.Products[row.Code])).ToList();
        return new StockForecastDto(target, scope.MonthDate, newest.PeriodTo, query.Cover, cards, season, query.Page,
            query.PageSize, chosen.Count, StockFilter.Page(chosen, query));
    }

    /// <summary>The row of a code that needs buying; null when it sells too little or has enough.</summary>
    public static ForecastRowDto? Row(StockScope scope, ProductSeries series, DateOnly target, int now, int lastYear,
        IReadOnlyList<decimal> index, int cover)
    {
        // Listed by the average; the forecast follows the median month (R-23 of reports/001).
        var average = scope.Average(series);
        if (average < MinAverage)
            return null;
        var median = scope.Median(series);
        var stockNow = StockRules.Stock(series, now);
        var forecast = Enumerable.Range(0, ForecastMonths)
            .Select(ahead => median * index[target.AddMonths(ahead).Month - 1])
            .ToList();
        var buy = Math.Round(forecast.Take(cover).Sum() - stockNow, MidpointRounding.AwayFromZero);
        if (buy <= 0)
            return null;
        return new ForecastRowDto(series.Code, series.Name, series.Group, stockNow, StockRules.One(average),
            lastYear >= 0 ? series.Sold[lastYear] : null,
            forecast.Select(value => Math.Round(value, MidpointRounding.AwayFromZero)).ToList(),
            median > 0 ? StockRules.One(stockNow / (median / StockRules.DaysPerMonth)) : null, buy,
            StockRules.Money(scope.Money(series, buy)), StockRules.One(median));
    }
}
