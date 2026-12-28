using BuildingBlocks.Api.Authorization;
using Catalog.Api.Endpoints.Warehouses.GetAdminProductWarehouseStocks;
using Catalog.Api.Endpoints.Warehouses.GetAdminWarehouses;
using Catalog.Api.Endpoints.Warehouses.SetAdminWarehouseDescription;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.Warehouses;

/// <summary>The admin «Склади» and the stock by warehouse of products, for staff only (spec catalog/017).</summary>
public static class WarehousesEndpoints
{
    public static IEndpointRouteBuilder MapWarehousesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var warehouses = endpoints.MapGroup("api/admin/warehouses")
            .WithTags("AdminWarehouses")
            .RequirePermission(PermissionCodes.Sections.CatalogWarehouses);
        GetAdminWarehousesEndpoint.Map(warehouses);
        SetAdminWarehouseDescriptionEndpoint.Map(warehouses);

        // Read on the product pages and at checkout, so those sections open it without «Склади».
        var stocks = endpoints.MapGroup("api/admin/warehouse-stocks")
            .WithTags("AdminWarehouses")
            .RequirePermission(PermissionCodes.Sections.CatalogProducts, PermissionCodes.Sections.SalesOrders,
                PermissionCodes.Sections.CatalogWarehouses);
        GetAdminProductWarehouseStocksEndpoint.Map(stocks);

        return endpoints;
    }
}
