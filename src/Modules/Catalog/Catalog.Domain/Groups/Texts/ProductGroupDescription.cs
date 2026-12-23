namespace Catalog.Domain.Groups.Texts;

/// <summary>
/// The full description of a model: sanitized HTML for the site page and the same words as plain text for the
/// meta description and the Google Merchant feed. Both are empty when nothing is written.
/// </summary>
public readonly record struct ProductGroupDescription
{
    public const int MaxLength = 20_000;

    private readonly string? _html;
    private readonly string? _text;

    private ProductGroupDescription(string html, string text) => (_html, _text) = (html, text);

    public static ProductGroupDescription Empty => default;

    public string Html => _html ?? string.Empty;
    public string Text => _text ?? string.Empty;

    /// <summary><paramref name="html"/> must already be sanitized; <paramref name="text"/> is its plain text.</summary>
    public static DomainResult<ProductGroupDescription> Create(string? html, string? text)
    {
        var trimmedHtml = html?.Trim() ?? string.Empty;
        var trimmedText = text?.Trim() ?? string.Empty;
        var longest = Math.Max(trimmedHtml.Length, trimmedText.Length);
        if (longest > MaxLength)
            return ProductGroupErrors.TooLong(nameof(ProductGroupText.Description), MaxLength, longest);

        return new ProductGroupDescription(trimmedHtml, trimmedText);
    }

    public static ProductGroupDescription FromStorage(string html, string text) => new(html, text);
}
