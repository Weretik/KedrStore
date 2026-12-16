using Identity.Api.Endpoints.Roles.Shared;
using Identity.Application.Features.Roles.Commands.ChangeRole;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles.ChangeRole;

internal static class ChangeRoleEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{roleId:guid}", Handle)
            .WithName("updateStaffRole")
            .WithSummary("Change a staff role's title, description and permissions")
            .WithDescription("Permission `system.roles:edit`. Sets the whole permission set. The administrator role answers 403; a stale version 409. Users get the change within a minute.")
            .Produces<StaffRoleResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(Guid roleId, [FromBody] ChangeRoleRequest request, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ChangeRoleCommand(roleId, request.Title, request.Description, request.Permissions, request.Version),
            cancellationToken);
        return result.Status == Ardalis.Result.ResultStatus.Ok
            ? TypedResults.Ok(StaffRoleResponse.From(result.Value))
            : result.ToProblem(http);
    }
}
