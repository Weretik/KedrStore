using Catalog.Contracts.Warehouses;

namespace Catalog.Application.Features.Warehouses.Queries.GetWarehouses;

/// <summary>The warehouses 1C has now, by name (spec catalog/017 SC-01).</summary>
public sealed record GetWarehousesQuery : IQuery<Result<AdminWarehouseListDto>>;
