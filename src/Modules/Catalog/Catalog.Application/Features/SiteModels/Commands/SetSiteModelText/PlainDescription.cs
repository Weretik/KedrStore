using System.Net;
using System.Text.RegularExpressions;

namespace Catalog.Application.Features.SiteModels.Commands.SetSiteModelText;

/// <summary>
/// Turns a plain-text description into HTML: a blank line starts a paragraph, a line break stays one. The
/// migration that added the HTML converts the saved texts the same way.
/// </summary>
internal static partial class PlainDescription
{
    public static string ToHtml(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var paragraphs = BlankLines().Split(text.Trim().ReplaceLineEndings("\n"))
            .Select(paragraph => WebUtility.HtmlEncode(paragraph).Replace("\n", "<br>", StringComparison.Ordinal));
        return $"<p>{string.Join("</p><p>", paragraphs)}</p>";
    }

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLines();
}
