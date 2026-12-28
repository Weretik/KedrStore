namespace Catalog.Contracts.Warehouses;

/// <summary>Where the asked products are (spec catalog/017 WS-06).</summary>
/// <param name="SyncedAt">When 1C last sent the stock by warehouse; null before the first sync.</param>
/// <param name="Items">One entry for each asked product, also when no warehouse holds it.</param>
public sealed record ProductWarehouseStocksDto(DateTimeOffset? SyncedAt, IReadOnlyList<ProductWarehouseStockDto> Items);

/// <param name="Warehouses">Only warehouses that hold the product, the largest quantity first.</param>
public sealed record ProductWarehouseStockDto(int ProductId, IReadOnlyList<WarehouseQuantityDto> Warehouses);

public sealed record WarehouseQuantityDto(string WarehouseId, string WarehouseName, decimal Quantity);
