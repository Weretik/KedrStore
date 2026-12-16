using BuildingBlocks.Api.Authorization;
using Identity.Api.Endpoints.Roles.ChangeRole;
using Identity.Api.Endpoints.Roles.CreateRole;
using Identity.Api.Endpoints.Roles.DeleteRole;
using Identity.Api.Endpoints.Roles.GetPermissionCatalog;
using Identity.Api.Endpoints.Roles.GetRoles;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles;

/// <summary>«Система → Ролі та доступ» (spec identity/003): staff roles and the permissions they give.</summary>
public static class RolesEndpoints
{
    public static IEndpointRouteBuilder MapRolesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("api/admin/roles")
            .WithTags("AdminRoles")
            // «Користувачі» reads the list to offer roles (spec identity/003 R-9).
            .RequirePermission(PermissionCodes.Sections.SystemRoles, PermissionCodes.Sections.SystemUsers);
        GetRolesEndpoint.Map(admin);
        GetPermissionCatalogEndpoint.Map(admin);
        CreateRoleEndpoint.Map(admin);
        ChangeRoleEndpoint.Map(admin);
        DeleteRoleEndpoint.Map(admin);
        return endpoints;
    }
}
