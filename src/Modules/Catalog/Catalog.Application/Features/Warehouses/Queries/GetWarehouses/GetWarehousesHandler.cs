using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Warehouses;

namespace Catalog.Application.Features.Warehouses.Queries.GetWarehouses;

/// <summary>1C has about twenty warehouses, so the list has no paging (database rules 1.4).</summary>
public sealed class GetWarehousesHandler(IReadCatalogDbContext db)
    : IQueryHandler<GetWarehousesQuery, Result<AdminWarehouseListDto>>
{
    public async ValueTask<Result<AdminWarehouseListDto>> Handle(GetWarehousesQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.Warehouses.AsNoTracking()
            .Where(warehouse => warehouse.IsActive)
            .OrderBy(warehouse => warehouse.Name)
            .Select(warehouse => new
            {
                warehouse.Id, warehouse.Name, warehouse.Description, warehouse.SyncedAt,
                ProductCount = db.WarehouseStocks.Count(stock =>
                    stock.WarehouseId == warehouse.Id && db.Products.Any(product => product.Id == stock.ProductId)),
            })
            .ToListAsync(cancellationToken);

        return Result.Success(new AdminWarehouseListDto(
            rows.Count == 0 ? null : rows.Max(row => row.SyncedAt),
            rows.Select(row => new AdminWarehouseDto(row.Id.Value, row.Name, row.Description, row.ProductCount)).ToArray()));
    }
}
