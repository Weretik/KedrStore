using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
namespace Host.Api.Security;

/// <summary>
/// The fallback (signed in) and the two named policies. Every admin section is checked by its permission
/// (spec identity/003), which the Identity module's handler reads from the role's stored rights.
/// </summary>
public static class AuthorizationPoliciesRegistrationExtensions
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(PolicyNames.RequireAdminRole, policy =>
                policy.RequireRole(RoleNames.Administrators));

            options.AddPolicy(PolicyNames.Staff, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(PermissionRequirement.ForStaff()));
        });

        return services;
    }
}
