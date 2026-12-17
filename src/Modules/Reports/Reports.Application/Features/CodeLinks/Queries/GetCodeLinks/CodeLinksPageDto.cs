namespace Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;

public sealed record CodeLinksPageDto(
    CodeLinksSummaryDto Summary,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<UnlinkedNameDto> Rows);

/// <param name="WithoutPair">Sales names without a code (not «Не товар»).</param>
/// <param name="StrongSuggestions">Of them, names whose best suggestion scores at least 90 %.</param>
/// <param name="Resolved">Sales names that already have a code.</param>
public sealed record CodeLinksSummaryDto(int WithoutPair, int StrongSuggestions, int Resolved);

/// <param name="Months">Months with a sale of the name.</param>
/// <param name="Dollars">Dollar turnover over every stored month.</param>
public sealed record UnlinkedNameDto(
    string Name,
    string Key,
    int Months,
    DateOnly LastMonth,
    decimal Quantity,
    decimal Dollars,
    IReadOnlyList<CodeSuggestionDto> Suggestions);

/// <param name="Score">Similarity 0–100.</param>
/// <param name="Verdict">`same`, `otherSize`, `otherColour` or `extraWord`.</param>
/// <param name="Words">The words that differ.</param>
public sealed record CodeSuggestionDto(
    string Code,
    string Name,
    string? Group,
    int Score,
    string Verdict,
    IReadOnlyList<string> Words);
