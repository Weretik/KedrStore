using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>S-15: why the movement «Расход» and the sold quantity differ.</summary>
public enum DiscrepancyReason
{
    MoreOut = 1,
    MoreSold = 2,
    SoldWithoutOut = 3,
    BigOutWithoutSale = 4,
}

/// <summary>S-15 «Розбіжності». Pure.</summary>
public static class DiscrepancyRules
{
    public const decimal BigOut = 50m;

    /// <summary>Out − sold of a stored movement month when it is at least 1 either way; else null.</summary>
    public static decimal? Difference(ProductSeries series, int k)
    {
        var difference = (series.Movement[k]?.Out ?? 0m) - series.Sold[k];
        return Math.Abs(difference) >= 1m ? difference : null;
    }

    public static DiscrepancyReason Reason(decimal outQuantity, decimal sold, decimal difference) =>
        outQuantity == 0 && sold > 0 ? DiscrepancyReason.SoldWithoutOut
        : sold == 0 && outQuantity >= BigOut ? DiscrepancyReason.BigOutWithoutSale
        : difference > 0 ? DiscrepancyReason.MoreOut
        : DiscrepancyReason.MoreSold;
}
