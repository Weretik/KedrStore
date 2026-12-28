namespace Catalog.Contracts.Warehouses;

/// <summary>The admin «Склади» (spec catalog/017).</summary>
/// <param name="SyncedAt">When 1C last sent the list; null before the first sync.</param>
public sealed record AdminWarehouseListDto(DateTimeOffset? SyncedAt, IReadOnlyList<AdminWarehouseDto> Items);

/// <param name="Id">The 1C code.</param>
/// <param name="Description">Written by staff; null when empty.</param>
/// <param name="ProductCount">Products the warehouse holds now.</param>
public sealed record AdminWarehouseDto(string Id, string Name, string? Description, int ProductCount);
