using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Api.Authorization;

/// <summary>Checks a permission inside a handler or middleware, where a part of a request needs more than its endpoint.</summary>
public static class PermissionHttpContextExtensions
{
    /// <summary>Whether the signed-in user holds any one of these codes (spec identity/003 R-5).</summary>
    public static Task<bool> HasAnyPermissionAsync(this HttpContext http, params string[] codes) =>
        PassesAsync(http, PermissionRequirement.ForAnyOf(codes));

    /// <summary>Whether the signed-in user has a staff role.</summary>
    public static Task<bool> IsStaffAsync(this HttpContext http) => PassesAsync(http, PermissionRequirement.ForStaff());

    private static async Task<bool> PassesAsync(HttpContext http, PermissionRequirement requirement)
    {
        var authorization = http.RequestServices.GetRequiredService<IAuthorizationService>();
        return (await authorization.AuthorizeAsync(http.User, http, requirement)).Succeeded;
    }
}
