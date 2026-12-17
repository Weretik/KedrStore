namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

/// <summary>
/// Spec reports/002 R-21: what else to offer the buyer <paramref name="Buyer"/> (its key; a name is turned into its key)
/// from what similar buyers took over the 12 newest stored months, and what it stopped taking.
/// </summary>
public sealed record GetBuyerSuggestionsQuery(string Buyer) : IQuery<Result<BuyerSuggestionsDto>>;
