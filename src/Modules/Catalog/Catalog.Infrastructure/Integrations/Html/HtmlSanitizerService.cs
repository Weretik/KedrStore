using Catalog.Application.Abstractions.Integrations;
using Ganss.Xss;

namespace Catalog.Infrastructure.Integrations.Html;

/// <summary>
/// Allow-list: p, br, strong, em, ul, ol, li, h2, h3 and a[href] with http, https, or a site-relative path.
/// Everything else is removed, not escaped.
/// </summary>
internal sealed class HtmlSanitizerService : IHtmlSanitizerService
{
    private readonly HtmlSanitizer _sanitizer = HtmlSanitizerFactory.Create(HtmlSanitizerFactory.TextTags, ["href"]);

    public string Sanitize(string html) => _sanitizer.Sanitize(html).Trim();
}
