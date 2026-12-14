namespace Catalog.Domain.Products;

/// <summary>The admin's «Показувати на сайті» choice; it wins over the 1C flag (spec catalog/014 SV-01).</summary>
public enum ProductSiteVisibility
{
    /// <summary>Follow the flag 1C sends.</summary>
    AsOneC = 0,
    /// <summary>On the site even when 1C says no.</summary>
    Shown = 1,
    /// <summary>Off the site even when 1C says yes.</summary>
    Hidden = 2,
}
