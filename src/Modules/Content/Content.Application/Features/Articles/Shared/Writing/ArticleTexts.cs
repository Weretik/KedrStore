using Content.Application.Abstractions.Integrations;
using Content.Application.Features.Articles.Shared.Reading;
namespace Content.Application.Features.Articles.Shared.Writing;

internal static class ArticleTexts
{
    /// <summary>Turns admin input into domain texts with the body cleaned of anything but allowed formatting.</summary>
    public static IReadOnlyCollection<ArticleText> Sanitized(IEnumerable<ArticleTextInput> texts, IArticleHtmlSanitizer sanitizer)
        => texts.Select(text => new ArticleText(text.Language, text.Title, text.Excerpt, sanitizer.Sanitize(text.BodyHtml),
            text.SeoTitle, text.MetaDescription))
            .ToList();

    /// <summary>Whether any language has its own search title or description.</summary>
    public static bool HaveSeo(IEnumerable<ArticleTextInput> texts)
        => texts.Any(text => !string.IsNullOrWhiteSpace(text.SeoTitle) || !string.IsNullOrWhiteSpace(text.MetaDescription));

    /// <summary>Whether the input gives the article another address, search title or description.</summary>
    public static bool ChangeSeo(Article article, string slug, IEnumerable<ArticleTextInput> texts)
        => slug != article.Slug || texts.Any(text => article.Text(text.Language).ChangesSeo(text.SeoTitle, text.MetaDescription));
}
