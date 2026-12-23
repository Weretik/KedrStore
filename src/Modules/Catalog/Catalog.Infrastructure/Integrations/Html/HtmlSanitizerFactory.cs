using Ganss.Xss;

namespace Catalog.Infrastructure.Integrations.Html;

/// <summary>Builds the sanitizers of admin-written site texts: allow-listed tags and attributes, no styles.</summary>
internal static class HtmlSanitizerFactory
{
    /// <summary>What the category text and the model description share.</summary>
    public static readonly IReadOnlyList<string> TextTags =
        ["p", "br", "strong", "em", "ul", "ol", "li", "h2", "h3", "a"];

    /// <summary>Links keep http, https, or a site path ("/..."), not a protocol-relative or page-relative one.</summary>
    public static HtmlSanitizer Create(IEnumerable<string> tags, IEnumerable<string> attributes)
    {
        var sanitizer = new HtmlSanitizer(new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase),
            AllowedAttributes = new HashSet<string>(attributes, StringComparer.OrdinalIgnoreCase),
            AllowedSchemes = new HashSet<string>(["http", "https"], StringComparer.OrdinalIgnoreCase),
            UriAttributes = new HashSet<string>(["href"], StringComparer.OrdinalIgnoreCase),
            AllowedCssProperties = new HashSet<string>(),
            AllowedAtRules = new HashSet<AngleSharp.Css.Dom.CssRuleType>()
        })
        {
            KeepChildNodes = true
        };

        sanitizer.FilterUrl += (_, args) =>
        {
            if (!IsAllowedLink(args.OriginalUrl.Trim()))
                args.SanitizedUrl = null;
        };

        return sanitizer;
    }

    private static bool IsAllowedLink(string url)
        => url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal)
           || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
           || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
