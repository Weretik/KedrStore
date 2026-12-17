using System.Text.Json;
using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Input;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

/// <summary>S-15 «Розбіжності» (reference `metrics2.py`). Pure.</summary>
public static class DiscrepanciesCalculator
{
    public static StockDiscrepanciesDto Build(StockScope scope, GetStockDiscrepanciesQuery query)
    {
        var rows = Rows(scope);
        var byMonth = scope.Window.Select((k, position) => new DiscrepancyMonthDto(scope.Data.Timeline[k],
                rows.Count(row => row.Differences[position] is not null)))
            .ToList();
        var all = byMonth.Sum(month => month.Count);
        var worst = byMonth.Where(month => month.Count > 0).MaxBy(month => month.Count);
        var moreOut = rows.Where(row => row.Direction == "moreOut").ToList();
        var moreSold = rows.Where(row => row.Direction == "moreSold").ToList();
        var cards = new DiscrepancyCardsDto(Count(moreOut), Count(moreSold),
            worst is null ? null : new DiscrepancyWorstMonthDto(worst.Month, worst.Count,
                StockRules.One(100m * worst.Count / all)));

        var chosen = rows
            .Where(row => query.Direction switch
            {
                DiscrepancyDirection.MoreOut => row.Direction == "moreOut",
                DiscrepancyDirection.MoreSold => row.Direction == "moreSold",
                _ => true,
            })
            .Where(row => StockFilter.Matches(query, scope.Data.Products[row.Code]))
            .ToList();
        return new StockDiscrepanciesDto(scope.MonthDate, scope.WindowMonths, cards, byMonth, query.Page,
            query.PageSize, chosen.Count, StockFilter.Page(chosen, query));
    }

    /// <summary>Every code with a difference in a window month, the biggest money first.</summary>
    public static IReadOnlyList<DiscrepancyRowDto> Rows(StockScope scope) =>
        scope.Products
            .Select(series => (Series: series,
                Differences: scope.Window.Select(k => DiscrepancyRules.Difference(series, k)).ToList()))
            .Where(item => item.Differences.Any(difference => difference is not null))
            .Select(item => Row(scope, item.Series, item.Differences))
            .OrderByDescending(row => row.Dollars).ThenByDescending(row => Math.Abs(row.Difference))
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();

    private static DiscrepancyRowDto Row(StockScope scope, ProductSeries series, IReadOnlyList<decimal?> differences)
    {
        var outQuantity = scope.Window.Sum(k => series.Movement[k]?.Out ?? 0m);
        var sold = scope.Window.Sum(k => series.Sold[k]);
        var difference = outQuantity - sold;
        var reason = DiscrepancyRules.Reason(outQuantity, sold, difference);
        return new DiscrepancyRowDto(series.Code, series.Name, series.Group, differences, outQuantity, sold, difference,
            StockRules.Money(scope.Money(series, Math.Abs(difference))), difference >= 0 ? "moreOut" : "moreSold",
            JsonNamingPolicy.CamelCase.ConvertName(reason.ToString()));
    }

    private static DiscrepancyCountDto Count(IReadOnlyList<DiscrepancyRowDto> rows) =>
        new(rows.Count, Math.Abs(rows.Sum(row => row.Difference)), StockRules.Money(rows.Sum(row => row.Dollars)));
}
