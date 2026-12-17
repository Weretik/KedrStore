using System.Text.Json;
using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Input;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

/// <summary>S-19 (reference `owner.py`; class borders as reports/002 R-19). Pure.</summary>
public static class StockAbcCalculator
{
    public const int SeriesMonths = 24;
    public const int RareZeroMonths = 8;
    public const double EvenVariation = 0.5;

    public static StockAbcDto Build(StockScope scope, GetStockAbcQuery query)
    {
        var m = scope.Month;
        var ranked = scope.Products
            .Select(series => (Series: series, Dollars: StockRules.Sum(series.Dollars, m - 11, m)))
            .Where(item => item.Dollars > 0)
            .OrderByDescending(item => item.Dollars).ThenBy(item => item.Series.Code, StringComparer.Ordinal)
            .ToList();
        var total = ranked.Sum(item => item.Dollars);
        var before = 0m;
        var rows = new List<(ProductSeries Series, decimal Dollars, StockClass Class, Stability Stability)>();
        foreach (var (series, dollars) in ranked)
        {
            var share = before / total;
            rows.Add((series, dollars, share < 0.8m ? StockClass.A : share < 0.95m ? StockClass.B : StockClass.C,
                StabilityOf(scope, series)));
            before += dollars;
        }

        var matrix = (from @class in Enum.GetValues<StockClass>()
                from stability in Enum.GetValues<Stability>()
                let cell = rows.Where(row => row.Class == @class && row.Stability == stability).ToList()
                let dollars = cell.Sum(row => row.Dollars)
                select new AbcCellDto(@class.ToString(), Name(stability), cell.Count, StockRules.Money(dollars),
                    total == 0 ? 0m : StockRules.One(dollars / total * 100m)))
            .ToList();

        var chosen = rows
            .Where(row => (query.Class is null || row.Class == query.Class) &&
                          (query.Stability is null || row.Stability == query.Stability))
            .Where(row => StockFilter.Matches(query, row.Series))
            .Select(row => new StockAbcRowDto(row.Series.Code, row.Series.Name, row.Series.Group, row.Class.ToString(),
                Name(row.Stability), StockRules.Money(row.Dollars), StockRules.One(scope.Average(row.Series)),
                scope.Stock(row.Series), scope.IsToOrder(row.Series),
                StockRules.Last(row.Series.Sold, m, SeriesMonths), StockRules.One(scope.Median(row.Series))))
            .ToList();
        return new StockAbcDto(scope.MonthDate, scope.MonthsUpTo(SeriesMonths), StockRules.Money(total), matrix,
            query.Page, query.PageSize, chosen.Count, StockFilter.Page(chosen, query));
    }

    /// <summary>
    /// Over the timeline months among the 24 up to <c>M</c>: 8+ months without a sale is rare, else a coefficient of
    /// variation under 0.5 is even, else jumps.
    /// </summary>
    public static Stability StabilityOf(StockScope scope, ProductSeries series)
    {
        var from = Math.Max(0, scope.Month - SeriesMonths + 1);
        var sold = series.Sold.Skip(from).Take(scope.Month - from + 1).Select(value => (double)value).ToList();
        if (sold.Count(value => value <= 0) >= RareZeroMonths)
            return Stability.Rare;
        var mean = sold.Average();
        if (mean <= 0)
            return Stability.Rare;
        var deviation = Math.Sqrt(sold.Sum(value => (value - mean) * (value - mean)) / sold.Count);
        return deviation / mean < EvenVariation ? Stability.Even : Stability.Jumps;
    }

    private static string Name(Stability stability) => JsonNamingPolicy.CamelCase.ConvertName(stability.ToString());
}
