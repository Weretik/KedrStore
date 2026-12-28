namespace Catalog.Contracts.Pricing;

public sealed class CatalogPricingOptions
{
    public const string SectionName = "Catalog:Pricing";

    public int RetailPriceTypeId { get; init; } = 11;

    /// <summary>«****5 ЗАКУП»: shown only with the permission <c>extra.purchase-prices</c> (spec catalog/017 WS-09).</summary>
    public int PurchasePriceTypeId { get; init; } = 7;
}
