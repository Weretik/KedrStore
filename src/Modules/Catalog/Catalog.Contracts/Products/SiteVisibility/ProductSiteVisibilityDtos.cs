namespace Catalog.Contracts.Products.SiteVisibility;

/// <summary>The admin's choice: <see cref="SiteVisibilityValues"/>.</summary>
public sealed record SetProductSiteVisibilityRequest(string SiteVisibility);

/// <summary>
/// The result after a change: <paramref name="ExportToSite"/> is what the site uses, <paramref name="ExportToSiteOneC"/>
/// what 1C sent, <paramref name="SiteVisibility"/> the admin's choice.
/// </summary>
public sealed record ProductSiteVisibilityDto(int ProductId, bool ExportToSite, bool ExportToSiteOneC, string SiteVisibility);
