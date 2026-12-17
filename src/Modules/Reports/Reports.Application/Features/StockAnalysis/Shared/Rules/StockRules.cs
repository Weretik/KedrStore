using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>
/// The basic figures of a code at the end of month index <c>m</c> (spec reports/003, notation of «Analysis»); months
/// before the timeline count as zero. Pure.
/// </summary>
public static class StockRules
{
    /// <summary>S-17, S-18: days in an average month.</summary>
    public const decimal DaysPerMonth = 30.4m;

    /// <summary>The sum of <paramref name="values"/> from index <paramref name="from"/> to <paramref name="to"/>, both inclusive.</summary>
    public static decimal Sum(decimal[] values, int from, int to)
    {
        var sum = 0m;
        for (var index = Math.Max(0, from); index <= Math.Min(to, values.Length - 1); index++)
            sum += values[index];
        return sum;
    }

    /// <summary>avgN: sold over the N calendar months up to <paramref name="m"/> ÷ N.</summary>
    public static decimal Average(ProductSeries series, int m, int months) =>
        Sum(series.Sold, m - months + 1, m) / months;

    /// <summary>
    /// medN (R-23 of reports/001, owner 2026-12-17): the median of the N calendar months up to <paramref name="m"/>,
    /// months without a sale counted as zero; one spike month does not lift it.
    /// </summary>
    public static decimal Median(ProductSeries series, int m, int months) =>
        Comparison.MonthStatistics.Median(Last(series.Sold, m, months));

    /// <summary>The average of the N months before <paramref name="k"/> (S-13).</summary>
    public static decimal AverageBefore(ProductSeries series, int k, int months) =>
        Sum(series.Sold, k - months, k - 1) / months;

    /// <summary>S-7: dollars ÷ dollar quantity over 12 months up to <paramref name="m"/>, else 24, else none.</summary>
    public static decimal? Price(ProductSeries series, int m)
    {
        foreach (var months in new[] { 12, 24 })
        {
            var quantity = Sum(series.DollarQuantity, m - months + 1, m);
            if (quantity > 0)
                return Sum(series.Dollars, m - months + 1, m) / quantity;
        }

        return null;
    }

    /// <summary>Stock at the end of the month: never below zero; zero without a row.</summary>
    public static decimal Stock(ProductSeries series, int m) =>
        Math.Max(0m, series.Movement[m]?.End ?? 0m);

    /// <summary>ns: whole months without a sale counting back from <paramref name="m"/> (sold in m → 0).</summary>
    public static int MonthsWithoutSales(ProductSeries series, int m)
    {
        var months = 0;
        for (var index = m; index >= 0 && series.Sold[index] <= 0; index--)
            months++;
        return months;
    }

    /// <summary>The newest month up to <paramref name="m"/> with a sale.</summary>
    public static int? LastSale(ProductSeries series, int m)
    {
        for (var index = m; index >= 0; index--)
            if (series.Sold[index] > 0)
                return index;
        return null;
    }

    /// <summary>The newest month up to <paramref name="m"/> with an incoming batch and its quantity.</summary>
    public static (int Month, decimal Quantity)? LastIncoming(ProductSeries series, int m)
    {
        for (var index = m; index >= 0; index--)
            if (series.Movement[index] is { In: > 0 } cell)
                return (index, cell.In);
        return null;
    }

    /// <summary>Months the stock lasts at this average; null without sales.</summary>
    public static decimal? Cover(decimal stock, decimal average) => average > 0 ? stock / average : null;

    /// <summary>The <paramref name="count"/> values up to index <paramref name="m"/>, oldest first; before the timeline 0.</summary>
    public static IReadOnlyList<decimal> Last(decimal[] values, int m, int count) =>
        Enumerable.Range(m - count + 1, count).Select(index => index >= 0 && index < values.Length ? values[index] : 0m)
            .ToList();

    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal One(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    public static decimal? One(decimal? value) => value is { } number ? One(number) : null;

    /// <summary>A percent change from <paramref name="before"/> to <paramref name="now"/>, one decimal; null from zero.</summary>
    public static decimal? Change(decimal now, decimal before) => before == 0 ? null : One((now - before) / before * 100m);
}
