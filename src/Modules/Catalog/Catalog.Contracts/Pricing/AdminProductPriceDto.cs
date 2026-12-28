namespace Catalog.Contracts.Pricing;

/// <summary>One price of a product in the admin (spec catalog/017 WS-08), in the currency of its price type.</summary>
/// <param name="Currency">«UAH» or «USD».</param>
/// <param name="IsSitePrice">True for the price type the public site shows.</param>
public sealed record AdminProductPriceDto(int PriceTypeId, string PriceTypeName, decimal Amount, string Currency,
    bool IsSitePrice);
