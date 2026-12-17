namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

/// <summary>One buyer and one product over the window: its dollars (there was a dollar line).</summary>
public sealed record BuyerProductSum(string BuyerKey, string ProductKey, string ProductName, decimal Turnover);

/// <summary>One product of the chosen buyer in one month of the window: its dollars.</summary>
public sealed record BuyerMonthSum(DateOnly Month, string ProductKey, string ProductName, decimal Turnover);

/// <summary>Spec reports/002 R-21: similar buyers, suggestions and stopped products from the grouped sums; pure.</summary>
public static class SuggestionsCalculator
{
    public const int SimilarLimit = 20;
    public const int SuggestionsLimit = 50;
    public const int StoppedLimit = 20;
    public const int MinTakenBy = 2;
    public const int MinStoppedMonths = 3;
    public const int QuietMonths = 2;

    /// <param name="window">The window's months, oldest first.</param>
    /// <param name="own">The buyer's dollar sums per product and month; not empty.</param>
    /// <param name="all">Every buyer's dollar sum per product over the window, the chosen buyer's too.</param>
    public static BuyerSuggestionsDto Build(string buyerKey, string buyerName, string? buyerCode,
        IReadOnlyList<DateOnly> window, IReadOnlyList<BuyerMonthSum> own, IReadOnlyList<BuyerProductSum> all,
        IReadOnlyDictionary<string, string> productCodes)
    {
        var months = Math.Max(1, window.Count);
        var mine = own.Select(sum => sum.ProductKey).ToHashSet();

        var similar = all.Where(sum => sum.BuyerKey != buyerKey)
            .GroupBy(sum => sum.BuyerKey)
            .Select(group => (Buyer: group.Key, Overlap: group.Count(sum => mine.Contains(sum.ProductKey))))
            .Where(buyer => buyer.Overlap > 0 && buyer.Overlap * 2 >= mine.Count)
            .OrderByDescending(buyer => buyer.Overlap).ThenBy(buyer => buyer.Buyer, StringComparer.Ordinal)
            .Take(SimilarLimit)
            .Select(buyer => buyer.Buyer)
            .ToHashSet();

        var suggestions = all.Where(sum => similar.Contains(sum.BuyerKey) && !mine.Contains(sum.ProductKey))
            .GroupBy(sum => sum.ProductKey)
            .Where(group => group.Select(sum => sum.BuyerKey).Distinct().Count() >= MinTakenBy)
            .Select(group => new BuyerSuggestionDto(group.Key, group.Max(sum => sum.ProductName)!,
                productCodes.GetValueOrDefault(group.Key), group.Select(sum => sum.BuyerKey).Distinct().Count(),
                similar.Count,
                Math.Round(Median(group.GroupBy(sum => sum.BuyerKey)
                    .Select(buyer => buyer.Sum(sum => sum.Turnover) / months).ToList()), 2)))
            .OrderByDescending(item => item.TakenBy).ThenByDescending(item => item.UsualPerMonth)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();

        var quiet = window.TakeLast(QuietMonths).ToHashSet();
        var stopped = own.GroupBy(sum => sum.ProductKey)
            .Select(group => (Group: group, Months: group.Select(sum => sum.Month).Distinct().ToList()))
            .Where(item => item.Months.Count >= MinStoppedMonths && !item.Months.Any(quiet.Contains))
            .Select(item => new StoppedProductDto(item.Group.Key, item.Group.MaxBy(sum => sum.Month)!.ProductName,
                productCodes.GetValueOrDefault(item.Group.Key), item.Months.Max(), item.Months.Count,
                Math.Round(item.Group.Sum(sum => sum.Turnover) / item.Months.Count, 2)))
            .OrderByDescending(item => item.PerMonth).ThenBy(item => item.Name, StringComparer.Ordinal)
            .Take(StoppedLimit)
            .ToList();

        return new BuyerSuggestionsDto(buyerKey, buyerName, buyerCode, window,
            Math.Round(own.Sum(sum => sum.Turnover) / months, 2), mine.Count, similar.Count,
            suggestions.Sum(item => item.UsualPerMonth), suggestions.Take(SuggestionsLimit).ToList(), suggestions.Count,
            stopped);
    }

    private static decimal Median(IReadOnlyList<decimal> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}
