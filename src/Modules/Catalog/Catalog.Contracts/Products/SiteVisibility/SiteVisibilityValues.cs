namespace Catalog.Contracts.Products.SiteVisibility;

/// <summary>Wire values of «Показувати на сайті» (spec catalog/014 SV-01).</summary>
public static class SiteVisibilityValues
{
    /// <summary>Follow the 1C flag.</summary>
    public const string AsOneC = "asOneC";
    /// <summary>On the site even when 1C says no.</summary>
    public const string Shown = "shown";
    /// <summary>Off the site even when 1C says yes.</summary>
    public const string Hidden = "hidden";

    public static readonly IReadOnlyList<string> All = [AsOneC, Shown, Hidden];
}
