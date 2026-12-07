namespace Catalog.Contracts.SiteModels.Public;

/// <summary>
/// Products for the Google Merchant Center feed (spec catalog/013): every on-site product with a retail price and a
/// photo outside categories closed from search, ordered by 1C code. The site turns it into the feed XML.
/// </summary>
public sealed record PublicMerchantFeedDto(IReadOnlyList<PublicMerchantFeedItemDto> Items);

/// <param name="Id">The product's 1C code; the feed item id.</param>
/// <param name="Title">The product name of the language.</param>
/// <param name="Description">The model text the admin wrote (search, short, then full description); empty when none.</param>
/// <param name="ModelSlug">The page that shows the product: its model, or the product's own slug.</param>
/// <param name="Selection">Axis slug → value key that chooses the product on the model page; empty for a product of its own.</param>
/// <param name="GroupId">The model slug when an accepted model has several on-site products; otherwise <c>null</c>.</param>
/// <param name="Photo">The product photo URL.</param>
/// <param name="Price">The retail price in UAH, as on the site.</param>
/// <param name="InStock">Available to order by the catalog rule.</param>
/// <param name="CategoryPath">Names of the shown category path, the root first.</param>
/// <param name="Brand">«Производитель» from 1C; <c>null</c> when 1C has none.</param>
public sealed record PublicMerchantFeedItemDto(
    int Id,
    string Title,
    string Description,
    string ModelSlug,
    IReadOnlyDictionary<string, string> Selection,
    string? GroupId,
    string Photo,
    decimal Price,
    bool InStock,
    IReadOnlyList<string> CategoryPath,
    string? Brand);
