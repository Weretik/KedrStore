using Catalog.Domain.Warehouses;

namespace Catalog.Infrastructure.Persistence.Warehouses;

/// <summary>Stores a <see cref="WarehouseId"/> as its 1C code text.</summary>
internal sealed class WarehouseIdConverter() : ValueConverter<WarehouseId, string>(
    id => id.Value,
    value => WarehouseId.FromStorage(value));
