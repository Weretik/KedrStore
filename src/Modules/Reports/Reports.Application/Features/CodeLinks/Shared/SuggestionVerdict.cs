namespace Reports.Application.Features.CodeLinks.Shared;

/// <summary>S-8: what the words that differ between a sales name and a movement name say.</summary>
public enum SuggestionVerdict
{
    /// <summary>«Так, це він»: only words such as «kedr» or «акція» differ.</summary>
    Same = 1,

    /// <summary>A differing word has a digit: another size or model.</summary>
    OtherSize = 2,

    /// <summary>A differing word is a colour or finish.</summary>
    OtherColour = 3,

    /// <summary>Other words differ.</summary>
    ExtraWord = 4,
}

/// <summary>S-8 verdict of a suggestion. Pure.</summary>
public static class SuggestionVerdicts
{
    /// <summary>Words that never make two names different products.</summary>
    public static readonly IReadOnlySet<string> Ignored =
        new HashSet<string>(["kedr", "class", "no", "name", "акція", "акцiя", "акция"], StringComparer.Ordinal);

    /// <summary>Colour and finish codes and words of door hardware.</summary>
    public static readonly IReadOnlySet<string> Colours = new HashSet<string>(
    [
        "sn", "cp", "ab", "bk", "mab", "pb", "sb", "ss", "cr", "ni", "bl", "zn", "zcn", "zg", "gp", "pn", "ac", "mb",
        "msn", "psn", "mcf", "bn", "wh", "black", "white", "mat", "matt", "chrome", "gold", "bronze", "nickel",
        "satin", "graphite", "чорний", "чорна", "чорне", "білий", "біла", "біле", "черный", "белый", "хром", "золото",
        "бронза", "нікель", "никель", "сатин", "графіт", "графит", "матовий", "матовый", "латунь", "мідь", "медь",
    ], StringComparer.Ordinal);

    public static (SuggestionVerdict Verdict, IReadOnlyList<string> Words) Classify(string salesName, string movementName)
    {
        var first = NameSimilarity.Words(salesName);
        var second = NameSimilarity.Words(movementName);
        var differing = first.Except(second, StringComparer.Ordinal)
            .Concat(second.Except(first, StringComparer.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var meaningful = differing.Where(word => !Ignored.Contains(word)).ToList();
        var verdict = meaningful.Count == 0 ? SuggestionVerdict.Same
            : meaningful.Any(word => word.Any(char.IsDigit)) ? SuggestionVerdict.OtherSize
            : meaningful.Any(Colours.Contains) ? SuggestionVerdict.OtherColour
            : SuggestionVerdict.ExtraWord;
        return (verdict, differing);
    }
}
