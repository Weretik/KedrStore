using Identity.Application.Features.Roles.Commands.DeleteRole;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles.DeleteRole;

internal static class DeleteRoleEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{roleId:guid}", Handle)
            .WithName("deleteStaffRole")
            .WithSummary("Delete a staff role, moving its users to another role")
            .WithDescription("Permission `system.roles:delete`. A role with users needs `replacementRoleId` (400 without it). The administrator role answers 403.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(Guid roleId, [FromQuery] Guid? replacementRoleId, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteRoleCommand(roleId, replacementRoleId), cancellationToken);
        return result.Status == Ardalis.Result.ResultStatus.Ok ? TypedResults.NoContent() : result.ToProblem(http);
    }
}
