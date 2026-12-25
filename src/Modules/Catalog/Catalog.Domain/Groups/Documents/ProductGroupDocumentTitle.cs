namespace Catalog.Domain.Groups.Documents;

/// <summary>
/// How a document is named on the site: Ukrainian is required, an empty Russian title shows the Ukrainian one.
/// </summary>
public readonly record struct ProductGroupDocumentTitle
{
    public const int MaxLength = 150;

    private readonly string? _uk;
    private readonly string? _ru;

    private ProductGroupDocumentTitle(string uk, string ru) => (_uk, _ru) = (uk, ru);

    public string Uk => _uk ?? string.Empty;
    public string Ru => _ru ?? string.Empty;

    public static DomainResult<ProductGroupDocumentTitle> Create(string? uk, string? ru)
    {
        var trimmedUk = uk?.Trim() ?? string.Empty;
        var trimmedRu = ru?.Trim() ?? string.Empty;
        if (trimmedUk.Length == 0)
            return ProductGroupErrors.Required("TitleUk");
        if (trimmedUk.Length > MaxLength)
            return ProductGroupErrors.TooLong("TitleUk", MaxLength, trimmedUk.Length);
        if (trimmedRu.Length > MaxLength)
            return ProductGroupErrors.TooLong("TitleRu", MaxLength, trimmedRu.Length);

        return new ProductGroupDocumentTitle(trimmedUk, trimmedRu);
    }

    public static ProductGroupDocumentTitle FromStorage(string uk, string ru) => new(uk, ru);
}
