using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>
/// S-11 «Під замовлення»: in the window at least 6 active months (in or out), in ≈ out (|in − out| ≤ max(1, 5 % of
/// out)) in at least 80 % of them, and the highest end ≤ max(2, 5 % of the highest out). Reference `metrics2.py`.
/// </summary>
public static class ToOrderRule
{
    public const int MinActiveMonths = 6;
    public const decimal EqualShare = 0.8m;

    public static bool IsToOrder(ProductSeries series, IReadOnlyList<int> window)
    {
        var cells = window.Select(index => series.Movement[index]).OfType<MovementCell>().ToList();
        var active = cells.Where(cell => cell.In > 0 || cell.Out > 0).ToList();
        if (active.Count < MinActiveMonths)
            return false;
        var equal = active.Count(cell => Math.Abs(cell.In - cell.Out) <= Math.Max(1m, 0.05m * cell.Out));
        if (equal < EqualShare * active.Count)
            return false;
        var highestOut = cells.Max(cell => cell.Out);
        return cells.Max(cell => cell.End) <= Math.Max(2m, 0.05m * highestOut);
    }
}
