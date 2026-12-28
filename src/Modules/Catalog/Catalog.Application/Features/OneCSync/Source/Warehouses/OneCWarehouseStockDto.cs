namespace Catalog.Application.Features.OneCSync.Source.Warehouses;

public sealed record OneCWarehouseStockDto(int ProductId, string WarehouseId, decimal Stock);
