using BuildingBlocks.Api.Authorization;
using Catalog.Api.Endpoints.PriceTypes.GetAdminPriceTypes;
using Catalog.Api.Endpoints.PriceTypes.SetAdminPriceTypeCurrency;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.PriceTypes;

/// <summary>The admin «Типи цін»: the 1C price types and the currency staff set for each (spec sales/010).</summary>
public static class PriceTypesEndpoints
{
    public static IEndpointRouteBuilder MapPriceTypesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/price-types")
            .WithTags("AdminPriceTypes")
            .RequirePermission(PermissionCodes.Sections.CatalogPriceTypes);
        GetAdminPriceTypesEndpoint.Map(group);
        SetAdminPriceTypeCurrencyEndpoint.Map(group);

        return endpoints;
    }
}
