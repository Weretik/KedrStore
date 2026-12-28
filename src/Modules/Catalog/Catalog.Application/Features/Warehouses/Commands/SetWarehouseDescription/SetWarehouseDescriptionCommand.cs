namespace Catalog.Application.Features.Warehouses.Commands.SetWarehouseDescription;

/// <summary>Staff write or clear a warehouse's description (spec catalog/017 WS-02).</summary>
public sealed record SetWarehouseDescriptionCommand(string WarehouseId, string? Description) : ICommand<Result>;
