namespace Catalog.Domain.Groups.Texts;

/// <summary>Description and SEO texts of a model in one language (spec catalog/007): one text for all its products.</summary>
public class ProductGroupText : IAggregateRoot
{
    public static readonly IReadOnlyList<string> Languages = ["uk", "ru"];
    public const int ShortDescriptionMaxLength = 500;
    public const int SeoTitleMaxLength = 120;
    public const int SeoDescriptionMaxLength = 320;

    public ProductGroupId GroupId { get; private set; }
    public string Language { get; private set; } = null!;
    public string ShortDescription { get; private set; } = string.Empty;
    /// <summary>Plain text of <see cref="DescriptionHtml"/>.</summary>
    public string Description { get; private set; } = string.Empty;
    public string DescriptionHtml { get; private set; } = string.Empty;
    public string SeoTitle { get; private set; } = string.Empty;
    public string SeoDescription { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }
    /// <summary>Row version (PostgreSQL <c>xmin</c>): an admin form sends it back, so a save over newer data answers 409.</summary>
    public uint Version { get; private set; }

    /// <summary>The texts «Огляд» asks for: a short description and an SEO description.</summary>
    public bool IsComplete => ShortDescription.Length > 0 && SeoDescription.Length > 0;

    private ProductGroupText() { }

    public static ProductGroupText Create(ProductGroupId groupId, string language, DateTimeOffset now)
    {
        // The language comes from the validated request or the fixed language list.
        if (!Languages.Contains(language))
            throw new ArgumentOutOfRangeException(nameof(language), language, "Expected uk or ru.");

        return new ProductGroupText { GroupId = groupId, Language = language, UpdatedAt = now };
    }

    /// <summary>Replaces all four texts; blanks are stored as empty. Returns whether anything changed.</summary>
    public DomainResult<bool> Update(string? shortDescription, ProductGroupDescription description,
        string? seoTitle, string? seoDescription, DateTimeOffset now)
    {
        var checks = new DomainChecks();
        var values = (
            checks.Take(Text(shortDescription, ShortDescriptionMaxLength, nameof(ShortDescription))),
            description,
            checks.Take(Text(seoTitle, SeoTitleMaxLength, nameof(SeoTitle))),
            checks.Take(Text(seoDescription, SeoDescriptionMaxLength, nameof(SeoDescription))));
        if (checks.Error is { } error)
            return error;
        if (values == (ShortDescription, FullDescription, SeoTitle, SeoDescription))
            return false;

        (ShortDescription, FullDescription, SeoTitle, SeoDescription) = values;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Whether these SEO texts differ from the stored ones; blanks count as empty.</summary>
    public bool ChangesSeo(string? seoTitle, string? seoDescription) =>
        (seoTitle?.Trim() ?? string.Empty) != SeoTitle || (seoDescription?.Trim() ?? string.Empty) != SeoDescription;

    /// <summary>Replaces only the description (its pictures changed in the media library). Returns whether it changed.</summary>
    public bool ChangeDescription(ProductGroupDescription description, DateTimeOffset now)
    {
        if (description == FullDescription)
            return false;

        FullDescription = description;
        UpdatedAt = now;
        return true;
    }

    private ProductGroupDescription FullDescription
    {
        get => ProductGroupDescription.FromStorage(DescriptionHtml, Description);
        set => (DescriptionHtml, Description) = (value.Html, value.Text);
    }

    private static DomainResult<string> Text(string? value, int maxLength, string field)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length > maxLength)
            return ProductGroupErrors.TooLong(field, maxLength, trimmed.Length);

        return trimmed;
    }
}
