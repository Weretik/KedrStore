namespace Reports.Application.Features.Insights.Shared;

/// <summary>
/// Spec reports/002, percent convention: every share, percent and change of the insights is a percent from 0 to 100
/// (not a fraction), rounded to one decimal. Seasonality indexes are ratios, not percents (two decimals).
/// </summary>
public static class InsightPercent
{
    public const int Decimals = 1;

    /// <summary>A percent already computed, rounded to <see cref="Decimals"/>.</summary>
    public static decimal Round(decimal percent) => Math.Round(percent, Decimals);

    /// <summary><paramref name="part"/> in percent of <paramref name="whole"/>; 0 when the whole is 0.</summary>
    public static decimal Of(decimal part, decimal whole) => whole == 0m ? 0m : Round(part / whole * 100m);

    /// <summary>A change in percent of its base; null when the base is 0 (no percent can be given).</summary>
    public static decimal? Change(decimal difference, decimal baseValue) =>
        baseValue == 0m ? null : Round(difference / baseValue * 100m);
}
