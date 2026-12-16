using Identity.Api.Endpoints.Roles.Shared;
using Identity.Application.Features.Roles.Queries.GetRoles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles.GetRoles;

internal static class GetRolesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getStaffRoles")
            .WithSummary("List staff roles with their permissions")
            .WithDescription("Permission `system.roles:view`. The administrator role comes first, then by title.")
            .Produces<IReadOnlyList<StaffRoleResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRolesQuery(), cancellationToken);
        return TypedResults.Ok(result.Value.Select(StaffRoleResponse.From).ToList());
    }
}
