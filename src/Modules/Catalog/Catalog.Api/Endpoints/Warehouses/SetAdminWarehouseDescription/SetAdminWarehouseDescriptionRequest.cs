namespace Catalog.Api.Endpoints.Warehouses.SetAdminWarehouseDescription;

/// <param name="Description">Up to 500 characters; null or empty clears it.</param>
public sealed record SetAdminWarehouseDescriptionRequest(string? Description);
