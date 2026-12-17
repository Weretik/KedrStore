using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

/// <summary>
/// S-16 (reference `metrics3.py`): the dollars of every whole stored sales month; per calendar month the average over
/// its years; index = that ÷ the mean of the calendar months with data; 1.00 for a month without data. Pure.
/// </summary>
public static class SeasonIndex
{
    public static StockSeasonalityDto Build(StockData data)
    {
        var whole = data.SalesMonths.Where(month => month.IsWhole)
            .Select(month => (month.Month, Dollars: data.AllDollars[data.Timeline.IndexOf(month.Month)]))
            .ToList();
        var values = new decimal?[12];
        foreach (var calendar in whole.GroupBy(month => month.Month.Month))
            values[calendar.Key - 1] = calendar.Average(month => month.Dollars);
        var present = values.OfType<decimal>().ToList();
        var mean = present.Count == 0 ? 0m : present.Average();
        var index = values.Select(value => value is { } dollars && mean > 0
                ? Math.Round(dollars / mean, 2, MidpointRounding.AwayFromZero)
                : 1m)
            .ToList();

        var years = whole.GroupBy(month => month.Month.Year).OrderBy(year => year.Key)
            .Select(year =>
            {
                var byMonth = year.ToDictionary(month => month.Month.Month, month => month.Dollars);
                return new SeasonYearDto(year.Key, Enumerable.Range(1, 12)
                    .Select(calendar => byMonth.TryGetValue(calendar, out var dollars)
                        ? StockRules.Money(dollars)
                        : (decimal?)null)
                    .ToList());
            })
            .ToList();
        return new StockSeasonalityDto(index, years);
    }
}
