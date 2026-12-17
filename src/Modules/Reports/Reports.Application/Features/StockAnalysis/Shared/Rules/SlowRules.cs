using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>S-12: why stock lies: no sale for 3+ months, or more stock than a year of sales.</summary>
public enum SlowKind
{
    None = 0,
    NoSales = 1,
    OverYear = 2,
}

/// <summary>S-12 «Залежі», reference `final.py`. Pure.</summary>
public static class SlowRules
{
    public const int NoSalesMonths = 3;
    public const int SellOffMonths = 12;
    public const int YearMonths = 12;

    /// <summary>The kind at the end of <paramref name="m"/>; a «під замовлення» code is never slow.</summary>
    public static SlowKind Classify(ProductSeries series, int m, bool toOrder)
    {
        var stock = StockRules.Stock(series, m);
        if (stock <= 0 || toOrder)
            return SlowKind.None;
        if (StockRules.MonthsWithoutSales(series, m) >= NoSalesMonths)
            return SlowKind.NoSales;
        var average = StockRules.Average(series, m, YearMonths);
        return average > 0 && stock > YearMonths * average ? SlowKind.OverYear : SlowKind.None;
    }

    /// <summary>The trend of S-12: stock at the end of <paramref name="k"/> and no sale in the 3 months up to it.</summary>
    public static bool IsSlowAt(ProductSeries series, int k) =>
        (series.Movement[k]?.End ?? 0m) > 0 && StockRules.Sum(series.Sold, k - NoSalesMonths + 1, k) == 0;

    /// <summary>An incoming batch in the 12 months up to <paramref name="m"/> while nothing sold in them.</summary>
    public static bool IncomingWithoutSales(ProductSeries series, int m)
    {
        if (StockRules.Sum(series.Sold, m - YearMonths + 1, m) > 0)
            return false;
        for (var index = Math.Max(0, m - YearMonths + 1); index <= m; index++)
            if (series.Movement[index] is { In: > 0 })
                return true;
        return false;
    }
}
