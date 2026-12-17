using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>S-13: an incoming month after which the stock lasts more than 6 months.</summary>
public sealed record Overbought(int Month, decimal Incoming, decimal AverageBefore, decimal End, decimal Extra,
    decimal NextBatch);

/// <summary>S-14: the window months that ended at zero, the usual monthly sale and what could have been sold.</summary>
public sealed record Underbought(IReadOnlyList<int> ZeroMonths, decimal Average, decimal Lost);

/// <summary>S-13, S-14 (reference `final.py`). Pure; the caller leaves out «під замовлення» codes.</summary>
public static class PurchaseRules
{
    public const int BeforeMonths = 6;
    public const decimal TooMuchMonths = 6m;
    public const decimal BatchMonths = 3m;
    public const decimal MinUnderboughtAverage = 5m;

    /// <summary>The window month with the biggest extra stock; null when no month qualifies.</summary>
    public static Overbought? FindOverbought(ProductSeries series, IReadOnlyList<int> window)
    {
        Overbought? best = null;
        foreach (var k in window)
        {
            if (series.Movement[k] is not { In: > 0 } cell)
                continue;
            var average = StockRules.AverageBefore(series, k, BeforeMonths);
            if (average <= 0)
                continue;
            if (cell.End > TooMuchMonths * average && cell.End - cell.In <= TooMuchMonths * average &&
                cell.In >= BatchMonths * average)
            {
                var extra = cell.End - BatchMonths * average;
                if (best is null || extra > best.Extra)
                    best = new Overbought(k, cell.In, average, cell.End, extra,
                        Math.Max(1m, Math.Round(BatchMonths * average, MidpointRounding.AwayFromZero)));
            }
        }

        return best;
    }

    /// <summary>S-14 with avg12 at <paramref name="m"/>; null when it sells under 5 a month or nothing was lost.</summary>
    public static Underbought? FindUnderbought(ProductSeries series, int m, IReadOnlyList<int> window)
    {
        var average = StockRules.Average(series, m, 12);
        if (average < MinUnderboughtAverage)
            return null;
        var zero = new List<int>();
        var lost = 0m;
        foreach (var k in window)
        {
            if (series.Movement[k] is not { End: <= 0 })
                continue;
            var missed = Math.Max(0m, average - series.Sold[k]);
            if (missed <= 0)
                continue;
            zero.Add(k);
            lost += missed;
        }

        return zero.Count == 0 ? null : new Underbought(zero, average, lost);
    }
}
