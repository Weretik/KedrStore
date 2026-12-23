using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Catalog.Infrastructure.Integrations.Html;

/// <summary>The words of sanitized HTML: a blank line between blocks, one line per list item and line break.</summary>
internal static partial class HtmlPlainText
{
    public static string Of(IElement root)
    {
        var text = new StringBuilder();
        Append(root, text);
        return ExtraBlankLines().Replace(SpacesAroundLineBreak().Replace(text.ToString(), "\n"), "\n\n").Trim();
    }

    private static void Append(INode node, StringBuilder text)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child is IText words)
            {
                text.Append(Whitespace().Replace(words.Data, " "));
                continue;
            }

            var lineBreak = LineBreakOf(child);
            if (child.NodeName is not ("BR" or "LI"))
                text.Append(lineBreak);
            Append(child, text);
            text.Append(lineBreak);
        }
    }

    private static string LineBreakOf(INode node) => node.NodeName switch
    {
        "BR" or "LI" => "\n",
        // The editor wraps the text of a list item in a paragraph; the items stay on neighbouring lines.
        "P" when node.ParentElement?.NodeName == "LI" => string.Empty,
        "P" or "H2" or "H3" or "UL" or "OL" => "\n\n",
        _ => string.Empty
    };

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@" *\n *")]
    private static partial Regex SpacesAroundLineBreak();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExtraBlankLines();
}
