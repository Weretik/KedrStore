using System.Globalization;
using AngleSharp.Dom;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Abstractions.Media;
using Ganss.Xss;

namespace Catalog.Infrastructure.Integrations.Html;

/// <summary>
/// The category text allow-list plus pictures of the media library (img with its file id, alt, width and height).
/// Removed tags keep their text; script-like tags lose their content too.
/// </summary>
internal sealed class SiteModelDescriptionCleaner(IProductMediaLibrary library) : ISiteModelDescriptionCleaner
{
    private const string PictureTag = "img";

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public async Task<CleanSiteModelDescription> CleanAsync(string html, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(html);

        var body = Sanitizer.SanitizeDom(html).Body!;
        await LinkPicturesAsync(body, cancellationToken);

        var text = HtmlPlainText.Of(body);
        return text.Length == 0 && body.QuerySelector(PictureTag) is null
            ? new CleanSiteModelDescription(string.Empty, string.Empty)
            : new CleanSiteModelDescription(body.InnerHtml.Trim(), text);
    }

    private async Task LinkPicturesAsync(IElement body, CancellationToken cancellationToken)
    {
        var pictures = body.QuerySelectorAll(PictureTag)
            .Select(element => (Element: element, FileId: FileIdOf(element))).ToList();
        if (pictures.Count == 0)
            return;

        var ids = pictures.Where(picture => picture.FileId > 0).Select(picture => picture.FileId).Distinct().ToList();
        var urls = (await library.GetByIdsAsync(ids, cancellationToken)).ToDictionary(file => file.Id, file => file.Url);
        foreach (var (element, fileId) in pictures)
        {
            if (urls.TryGetValue(fileId, out var url))
                element.SetAttribute("src", url);
            else
                element.Remove();
        }
    }

    private static long FileIdOf(IElement picture)
        => long.TryParse(picture.GetAttribute(ISiteModelDescriptionCleaner.PictureFileIdAttribute), NumberStyles.None,
            CultureInfo.InvariantCulture, out var id) ? id : 0;

    private static HtmlSanitizer CreateSanitizer()
    {
        // The address of a picture comes from the library, so the one in the request is not even read.
        var sanitizer = HtmlSanitizerFactory.Create([.. HtmlSanitizerFactory.TextTags, PictureTag],
            ["href", "alt", "width", "height", ISiteModelDescriptionCleaner.PictureFileIdAttribute]);

        sanitizer.RemovingTag += (_, args) =>
        {
            if (args.Tag.LocalName is "script" or "style" or "template" or "noscript" or "iframe" or "object")
                args.Tag.TextContent = string.Empty;
        };

        return sanitizer;
    }
}
