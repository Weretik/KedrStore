using System.Text.Json;
using Reports.Application.Features.CodeLinks.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;

/// <summary>A movement code with its newest name and group, a candidate for a sales name.</summary>
public sealed record MovementName(string Code, string Name, string? Group);

/// <summary>
/// S-8 suggestions: the movement names sharing the most words with the sales name (at most 20) are scored by
/// <see cref="NameSimilarity"/>; the best 3 of at least 60 % are kept (the reference's cut-off). Pure.
/// </summary>
public sealed class CodeSuggestions
{
    public const int Candidates = 20;
    public const int Kept = 3;
    public const int MinScore = 60;
    public const int StrongScore = 90;

    private readonly IReadOnlyList<MovementName> _names;
    private readonly Dictionary<string, List<int>> _byWord = new(StringComparer.Ordinal);

    public CodeSuggestions(IReadOnlyList<MovementName> names)
    {
        _names = names;
        for (var index = 0; index < names.Count; index++)
            foreach (var word in NameSimilarity.Words(names[index].Name).Distinct(StringComparer.Ordinal))
            {
                if (!_byWord.TryGetValue(word, out var list))
                    _byWord[word] = list = [];
                list.Add(index);
            }
    }

    public IReadOnlyList<CodeSuggestionDto> For(string salesName)
    {
        var shared = new Dictionary<int, int>();
        foreach (var word in NameSimilarity.Words(salesName).Distinct(StringComparer.Ordinal))
            if (_byWord.TryGetValue(word, out var list))
                foreach (var index in list)
                    shared[index] = shared.GetValueOrDefault(index) + 1;

        return shared.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).Take(Candidates)
            .Select(pair => _names[pair.Key])
            .Select(name => (Name: name, Score: NameSimilarity.Score(salesName, name.Name)))
            .Where(item => item.Score >= MinScore)
            .OrderByDescending(item => item.Score).ThenBy(item => item.Name.Code, StringComparer.Ordinal)
            .Take(Kept)
            .Select(item =>
            {
                var (verdict, words) = SuggestionVerdicts.Classify(salesName, item.Name.Name);
                return new CodeSuggestionDto(item.Name.Code, item.Name.Name, item.Name.Group, item.Score,
                    JsonNamingPolicy.CamelCase.ConvertName(verdict.ToString()), words);
            })
            .ToList();
    }
}
