using BuildingBlocks.Api.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Wholesale.GetAdminWholesalePage;

using Content.Api.Endpoints.Wholesale.GetPublicWholesalePage;
using Content.Api.Endpoints.Wholesale.UpdateAdminWholesalePage;

namespace Content.Api.Endpoints.Wholesale;

/// <summary>
/// Admin editing of the site page «Співпраця» in both languages. The texts of the site page «Співпраця».
/// </summary>
public static class WholesaleEndpoints
{
    public static IEndpointRouteBuilder MapWholesaleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var adminWholesalePage = endpoints.MapGroup("api/admin/content/wholesale")
            .WithTags("AdminWholesalePage")
            .RequirePermission(PermissionCodes.Sections.SiteWholesale);
        GetAdminWholesalePageEndpoint.Map(adminWholesalePage);
        UpdateAdminWholesalePageEndpoint.Map(adminWholesalePage);

        var wholesalePage = endpoints.MapGroup("api/content")
            .WithTags("WholesalePage")
            .AllowAnonymous().RequireRateLimiting("PublicRead");
        GetPublicWholesalePageEndpoint.Map(wholesalePage);

        return endpoints;
    }
}
