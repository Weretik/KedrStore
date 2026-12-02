using Catalog.Application.Features.SiteModels.Shared.Public;
using Catalog.Contracts.SiteModels.Public;

namespace Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;

/// <summary>Selects and maps the products of the Google Merchant feed (spec catalog/013 R-01–R-04).</summary>
public static class MerchantFeedItems
{
    public static IReadOnlyList<PublicMerchantFeedItemDto> Build(PublicModelCatalog catalog, string language)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        return catalog.Products.Values
            .Where(IsSellable)
            .Select(product => (Product: product, Model: catalog.ModelOfProduct.GetValueOrDefault(product.Id)))
            .Where(pair => pair.Model is not null
                           && catalog.Categories.TryGetValue(pair.Model.CategoryId, out var category)
                           && !category.IsClosedFromSearch)
            .OrderBy(pair => pair.Product.Id.Value)
            .Select(pair => ToItem(catalog, pair.Product, pair.Model!, language))
            .ToList();
    }

    /// <summary>R-01: a retail price above zero and a photo.</summary>
    private static bool IsSellable(PublicProductFacts product)
        => product.Price is > 0 && product.Photo.Length > 0;

    private static PublicMerchantFeedItemDto ToItem(PublicModelCatalog catalog, PublicProductFacts product,
        PublicModelFacts model, string language)
        => new(
            product.Id.Value,
            product.Name(language),
            DescriptionOf(catalog.TextsOf(model, language)),
            model.Slug,
            model.IsAccepted ? catalog.SelectionOf(model, product.Id) : new Dictionary<string, string>(),
            model.IsAccepted && model.Products.Count > 1 ? model.Slug : null,
            product.Photo,
            product.Price!.Value,
            product.InStock,
            catalog.PathOf(model.CategoryId).Select(category => category.Name(language)).ToList(),
            product.Manufacturer.Length > 0 ? product.Manufacturer : null);

    /// <summary>R-03: the search description, else the short one, else the full one; empty when none is written.</summary>
    private static string DescriptionOf(PublicSiteModelTextDto texts)
        => new[] { texts.SeoDescription, texts.ShortDescription, texts.Description }
            .FirstOrDefault(text => text.Length > 0) ?? string.Empty;
}
