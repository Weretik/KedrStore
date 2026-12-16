using BuildingBlocks.Api.Authorization;
using Identity.Application.Abstractions.Roles;

namespace Identity.Api.Authorization;

/// <summary>
/// Checks <see cref="PermissionRequirement"/> (spec identity/003 R-5, R-6): the user's role claims give their
/// permissions, the HTTP method or <see cref="PermissionActionMetadata"/> gives the action.
/// </summary>
internal sealed class PermissionAuthorizationHandler(IRolePermissionsReader permissions)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // An anonymous caller fails on the signed-in requirement and gets 401; no reason to read roles.
        if (context.User.Identity?.IsAuthenticated != true)
            return;
        var http = context.Resource as HttpContext;
        var roles = context.User.Identities.SelectMany(identity => identity.FindAll(identity.RoleClaimType))
            .Select(claim => claim.Value);
        var access = await permissions.GetAsync(roles, http?.RequestAborted ?? CancellationToken.None);
        var action = http?.GetEndpoint()?.Metadata.GetMetadata<PermissionActionMetadata>()?.Action
                     ?? PermissionActionMetadata.OfMethod(http?.Request.Method ?? HttpMethods.Get);
        if (PermissionCheck.Passes(access, requirement, action))
            context.Succeed(requirement);
    }
}
