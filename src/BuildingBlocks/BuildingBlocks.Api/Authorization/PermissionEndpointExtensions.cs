using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;

namespace BuildingBlocks.Api.Authorization;

/// <summary>Puts a permission on an endpoint or a group (spec identity/003 R-5); several calls must all pass.</summary>
public static class PermissionEndpointExtensions
{
    /// <summary>The section's action of the HTTP method; a read also passes with <c>view</c> of a reader section.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string section, params string[] readers)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(Policy(PermissionRequirement.ForSection(section, readers)));

    /// <summary>Any one of these codes, such as a special action or the edit of any site section.</summary>
    public static TBuilder RequireAnyPermission<TBuilder>(this TBuilder builder, params string[] codes)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(Policy(PermissionRequirement.ForAnyOf(codes)));

    /// <summary>Checks the section with this action instead of the one of the HTTP method.</summary>
    public static TBuilder WithPermissionAction<TBuilder>(this TBuilder builder, string action)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new PermissionActionMetadata(action));

    private static AuthorizationPolicy Policy(PermissionRequirement requirement) =>
        new AuthorizationPolicyBuilder().RequireAuthenticatedUser().AddRequirements(requirement).Build();
}
