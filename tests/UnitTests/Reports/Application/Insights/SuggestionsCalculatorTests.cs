using Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;
using Reports.Application.Features.Insights.Shared;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 R-21.</summary>
public sealed class SuggestionsCalculatorTests
{
    private static readonly IReadOnlyList<DateOnly> Window =
        Enumerable.Range(1, 12).Select(month => new DateOnly(2026, month, 1)).ToList();

    private static readonly Dictionary<string, string> Codes = new() { ["x"] = "101" };

    /// <summary>The buyer «me» took a, b, c and d in January for 120 each.</summary>
    private static readonly KeyMonthSum[] Own =
    [
        new(Window[0], "a", "A", 120m), new(Window[0], "b", "B", 120m), new(Window[0], "c", "C", 120m),
        new(Window[0], "d", "D", 120m),
    ];

    private static IEnumerable<BuyerProductTotal> Buyer(string buyer, params (string Product, decimal Turnover)[] products) =>
        products.Select(product => new BuyerProductTotal(buyer, product.Product, product.Product.ToUpperInvariant(),
            product.Turnover));

    private static BuyerSuggestionsDto Build(IEnumerable<BuyerProductTotal> others, IReadOnlyList<KeyMonthSum>? own = null)
    {
        own ??= Own;
        var all = own.GroupBy(sum => sum.Key)
            .Select(group => new BuyerProductTotal("me", group.Key, group.First().Name, group.Sum(sum => sum.Dollars)))
            .Concat(others)
            .ToList();
        return SuggestionsCalculator.Build("me", "Я", "000001", Window, own, all, Codes);
    }

    [Fact]
    public void Similar_TakeAtLeastHalf_AndSuggestionsNeedTwoOfThem_WithTheMedianPerMonth()
    {
        var others = Buyer("s1", ("a", 1m), ("b", 1m), ("x", 120m))
            .Concat(Buyer("s2", ("a", 1m), ("b", 1m), ("c", 1m), ("x", 240m), ("y", 120m)))
            .Concat(Buyer("s3", ("a", 1m), ("y", 9999m), ("z", 1m)))
            .Concat(Buyer("s4", ("c", 1m), ("d", 1m), ("x", 600m), ("y", 360m), ("z", 1m)));

        var suggestions = Build(others);

        Assert.Equal(("me", "Я", "000001"), (suggestions.Key, suggestions.Name, suggestions.Code));
        Assert.Equal(3, suggestions.Similar);
        Assert.Equal(4, suggestions.Products);
        Assert.Equal(40m, suggestions.PerMonth);
        Assert.Equal(["x", "y"], suggestions.Suggestions.Select(item => item.Key));
        var x = suggestions.Suggestions[0];
        Assert.Equal(("X", "101", 3, 3, 20m), (x.Name, x.Code, x.TakenBy, x.SimilarTotal, x.UsualPerMonth));
        // y: s2 and s4 only (s3 is not similar): 10 and 30 a month.
        Assert.Equal((2, 20m), (suggestions.Suggestions[1].TakenBy, suggestions.Suggestions[1].UsualPerMonth));
        Assert.Equal(40m, suggestions.PotentialPerMonth);
        Assert.Equal(2, suggestions.SuggestionsTotal);
    }

    [Fact]
    public void Similar_AreAtMostTwenty_WithTheBiggestOverlap()
    {
        var others = Enumerable.Range(1, 25).SelectMany(index => index <= 5
            ? Buyer($"full{index:00}", ("a", 1m), ("b", 1m), ("c", 1m), ("d", 1m), ("w", 12m))
            : Buyer($"half{index:00}", ("a", 1m), ("b", 1m), ("v", 12m)));

        var suggestions = Build(others);

        Assert.Equal(20, suggestions.Similar);
        Assert.Equal((5, 20), (suggestions.Suggestions.Single(item => item.Key == "w").TakenBy,
            suggestions.Suggestions[0].SimilarTotal));
        Assert.Equal(15, suggestions.Suggestions.Single(item => item.Key == "v").TakenBy);
    }

    [Fact]
    public void Stopped_AreProductsOfThreeMonths_WithNothingInTheLastTwo()
    {
        KeyMonthSum[] own =
        [
            new(Window[0], "gone", "Пропав", 100m), new(Window[1], "gone", "Пропав", 100m),
            new(Window[2], "gone", "Пропав", 100m),
            new(Window[0], "still", "Бере", 10m), new(Window[5], "still", "Бере", 10m), new(Window[11], "still", "Бере", 10m),
            new(Window[3], "twice", "Двічі", 500m), new(Window[4], "twice", "Двічі", 500m),
            new(Window[7], "small", "Мало", 10m), new(Window[8], "small", "Мало", 10m), new(Window[9], "small", "Мало", 10m),
        ];

        var suggestions = Build([], own);

        Assert.Equal(["gone", "small"], suggestions.Stopped.Select(item => item.Key));
        var gone = suggestions.Stopped[0];
        Assert.Equal(("Пропав", Window[2], 3, 100m), (gone.Name, gone.LastMonth, gone.MonthsBought, gone.PerMonth));
        Assert.Equal(0, suggestions.Similar);
        Assert.Empty(suggestions.Suggestions);
    }
}
