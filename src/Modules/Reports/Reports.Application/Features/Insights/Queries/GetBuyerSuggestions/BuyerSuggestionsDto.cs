namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

/// <summary>
/// Spec reports/002 R-21 in dollars only, over the 12 newest stored months (<c>Months</c>, a running month included).
/// Similar buyers took at least half of this buyer's products; a suggestion is a product at least two of them took and
/// this buyer did not.
/// </summary>
/// <param name="PerMonth">The buyer's dollars in the window over the window's months.</param>
/// <param name="Products">How many products the buyer took in the window.</param>
/// <param name="Similar">How many similar buyers (at most 20) the suggestions come from.</param>
/// <param name="PotentialPerMonth">The sum of <c>UsualPerMonth</c> of every suggestion.</param>
/// <param name="Suggestions">At most 50, the most taken first; <c>SuggestionsTotal</c> counts them all.</param>
/// <param name="Stopped">Products taken in at least 3 months of the window and in neither of the last 2 stored months,
/// the biggest first, at most 20.</param>
public sealed record BuyerSuggestionsDto(
    string Key,
    string Name,
    string? Code,
    IReadOnlyList<DateOnly> Months,
    decimal PerMonth,
    int Products,
    int Similar,
    decimal PotentialPerMonth,
    IReadOnlyList<BuyerSuggestionDto> Suggestions,
    int SuggestionsTotal,
    IReadOnlyList<StoppedProductDto> Stopped);

/// <param name="TakenBy">How many of the similar buyers took the product.</param>
/// <param name="SimilarTotal">How many similar buyers there are.</param>
/// <param name="UsualPerMonth">The median, over the similar buyers that took it, of their dollars a month for it.</param>
public sealed record BuyerSuggestionDto(string Key, string Name, string? Code, int TakenBy, int SimilarTotal,
    decimal UsualPerMonth);

/// <param name="LastMonth">The last month of the window the buyer took it.</param>
/// <param name="PerMonth">The buyer's dollars for it over the months it took it.</param>
public sealed record StoppedProductDto(string Key, string Name, string? Code, DateOnly LastMonth, int MonthsBought,
    decimal PerMonth);
