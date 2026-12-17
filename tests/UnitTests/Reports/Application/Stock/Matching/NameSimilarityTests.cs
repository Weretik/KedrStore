using Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;
using Reports.Application.Features.CodeLinks.Shared;

namespace UnitTests.Reports.Application.Stock.Matching;

/// <summary>Spec reports/003 S-8: similarity, verdicts and the suggestions of a sales name.</summary>
public sealed class NameSimilarityTests
{
    [Fact]
    public void Score_Is100ForTheSameNormalisedName_AndLowerForOthers()
    {
        Assert.Equal(100, NameSimilarity.Score("Ручка  KEDR R01 SN", "ручка kedr r01 sn (шт.)"));
        Assert.InRange(NameSimilarity.Score("Ручка KEDR R01 SN", "Ручка KEDR R01 CP"), 80, 99);
        Assert.True(NameSimilarity.Score("Ручка", "Петля 100*75") < 60);
    }

    [Theory]
    [InlineData("Ручка R01 SN акція", "Ручка KEDR R01 SN (шт.)", SuggestionVerdict.Same)]
    [InlineData("Петля 100*75", "Петля 120*80", SuggestionVerdict.OtherSize)]
    [InlineData("Ручка R01 SN", "Ручка R01 CP", SuggestionVerdict.OtherColour)]
    [InlineData("Ручка R01 чорний", "Ручка R01", SuggestionVerdict.OtherColour)]
    [InlineData("Ручка R01 на розетці", "Ручка R01", SuggestionVerdict.ExtraWord)]
    public void Verdict_FollowsTheWordsThatDiffer(string sales, string movement, SuggestionVerdict expected) =>
        Assert.Equal(expected, SuggestionVerdicts.Classify(sales, movement).Verdict);

    [Fact]
    public void Verdict_ListsTheDifferingWords()
    {
        var (_, words) = SuggestionVerdicts.Classify("Петля 100*75 SN", "Петля 120*80 SN");

        Assert.Equal(["100*75", "120*80"], words);
    }

    [Fact]
    public void Suggestions_KeepTheBestThreeOfAtLeast60Percent_WithVerdicts()
    {
        var suggestions = new CodeSuggestions([
            new MovementName("1", "Ручка KEDR R01 SN", "Ручки"),
            new MovementName("2", "Ручка KEDR R01 CP", "Ручки"),
            new MovementName("3", "Ручка KEDR R02 SN", "Ручки"),
            new MovementName("4", "Ручка KEDR R01 AB", "Ручки"),
            new MovementName("5", "Петля 100*75", "Петлі"),
        ]);

        var found = suggestions.For("Ручка KEDR R01 SN акція");

        Assert.Equal(3, found.Count);
        Assert.Equal("1", found[0].Code);
        Assert.Equal("same", found[0].Verdict);
        Assert.True(found[0].Score >= found[1].Score && found[1].Score >= found[2].Score);
        Assert.DoesNotContain(found, item => item.Code == "5");
        Assert.Empty(suggestions.For("Щось зовсім інше"));
    }
}
