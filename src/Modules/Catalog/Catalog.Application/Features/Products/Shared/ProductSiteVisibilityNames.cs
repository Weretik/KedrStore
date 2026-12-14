using Catalog.Contracts.Products.SiteVisibility;

namespace Catalog.Application.Features.Products.Shared;

/// <summary>Maps «Показувати на сайті» between the domain and the wire (spec catalog/014 SV-01, SV-06).</summary>
public static class ProductSiteVisibilityNames
{
    public static string ToWire(ProductSiteVisibility visibility) => visibility switch
    {
        ProductSiteVisibility.Shown => SiteVisibilityValues.Shown,
        ProductSiteVisibility.Hidden => SiteVisibilityValues.Hidden,
        _ => SiteVisibilityValues.AsOneC,
    };

    public static ProductSiteVisibility? FromWire(string? value) => value switch
    {
        SiteVisibilityValues.AsOneC => ProductSiteVisibility.AsOneC,
        SiteVisibilityValues.Shown => ProductSiteVisibility.Shown,
        SiteVisibilityValues.Hidden => ProductSiteVisibility.Hidden,
        _ => null,
    };
}
