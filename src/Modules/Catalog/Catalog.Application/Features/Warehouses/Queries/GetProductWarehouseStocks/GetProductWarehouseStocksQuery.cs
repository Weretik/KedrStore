using Catalog.Contracts.Warehouses;

namespace Catalog.Application.Features.Warehouses.Queries.GetProductWarehouseStocks;

/// <summary>The stock by warehouse of a page of products or of the products in an order (spec catalog/017 WS-06).</summary>
public sealed record GetProductWarehouseStocksQuery(IReadOnlyList<int> ProductIds) : IQuery<Result<ProductWarehouseStocksDto>>;
