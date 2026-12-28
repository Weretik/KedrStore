using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.Products.Queries.GetAdminProductPrices;

/// <summary>Every price of a product (spec catalog/017 WS-08); purchase prices only for those who may see them (WS-09).</summary>
public sealed record GetAdminProductPricesQuery(int ProductId, bool IncludePurchasePrices)
    : IQuery<Result<IReadOnlyList<AdminProductPriceDto>>>;
