using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Warehouses;

namespace Catalog.Application.Features.Warehouses.Queries.GetProductWarehouseStocks;

public sealed class GetProductWarehouseStocksHandler(IReadCatalogDbContext db)
    : IQueryHandler<GetProductWarehouseStocksQuery, Result<ProductWarehouseStocksDto>>
{
    public async ValueTask<Result<ProductWarehouseStocksDto>> Handle(GetProductWarehouseStocksQuery query,
        CancellationToken cancellationToken)
    {
        var productIds = query.ProductIds.Distinct().Select(ProductId.Create).ToArray();
        var rows = await (
                from stock in db.WarehouseStocks.AsNoTracking()
                join warehouse in db.Warehouses.AsNoTracking() on stock.WarehouseId equals warehouse.Id
                where productIds.Contains(stock.ProductId) && warehouse.IsActive
                orderby stock.Quantity descending, warehouse.Name
                select new { stock.ProductId, WarehouseId = warehouse.Id, warehouse.Name, stock.Quantity })
            .ToListAsync(cancellationToken);
        var syncedAt = await db.Warehouses.AsNoTracking()
            .MaxAsync(warehouse => warehouse.StocksSyncedAt, cancellationToken);

        var byProduct = rows.ToLookup(row => row.ProductId,
            row => new WarehouseQuantityDto(row.WarehouseId.Value, row.Name, row.Quantity));
        return Result.Success(new ProductWarehouseStocksDto(syncedAt,
            productIds.Select(id => new ProductWarehouseStockDto(id.Value, byProduct[id].ToArray())).ToArray()));
    }
}
