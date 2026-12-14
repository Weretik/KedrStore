using Catalog.Domain.Products.Errors;

namespace Catalog.Domain.Products;

/// <summary>
/// «Показувати на сайті» (spec catalog/014): 1C's flag and the admin's choice are kept apart, and
/// <see cref="ExportToSite"/> is the result every reader uses. Only this root computes it (SV-02).
/// </summary>
public partial class Product
{
    /// <summary>The flag as 1C sent it last; the sync writes only this one (SV-03).</summary>
    public bool ExportToSiteOneC { get; private set; }

    /// <summary>The admin's choice; the sync never changes it.</summary>
    public ProductSiteVisibility SiteVisibility { get; private set; } = ProductSiteVisibility.AsOneC;

    /// <summary>Sets the admin's choice (SV-04). Returns whether the choice changed; <c>UpdatedAt</c> moves only then.</summary>
    public DomainResult<bool> SetSiteVisibility(ProductSiteVisibility visibility, DateTimeOffset now)
    {
        if (!Enum.IsDefined(visibility))
            return ProductErrors.SiteVisibilityUnknown();
        if (SiteVisibility == visibility)
            return false;

        SiteVisibility = visibility;
        ApplySiteVisibility();
        MarkAsUpdated(now);
        return true;
    }

    private void TakeExportToSiteFromOneC(bool exportToSite)
    {
        ExportToSiteOneC = exportToSite;
        ApplySiteVisibility();
    }

    private void ApplySiteVisibility() => ExportToSite = ResultOfSiteVisibility(ExportToSiteOneC);

    /// <summary>
    /// The result for a 1C value. The sync compares it with the stored one, so a result left wrong by a race between
    /// the sync and an admin change is put right by the next sync.
    /// </summary>
    private bool ResultOfSiteVisibility(bool exportToSiteOneC) => SiteVisibility switch
    {
        ProductSiteVisibility.Shown => true,
        ProductSiteVisibility.Hidden => false,
        _ => exportToSiteOneC,
    };
}
