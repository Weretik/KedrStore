using BuildingBlocks.Api.Authorization;
using Identity.Application.Features.Users.Commands.RemoveStaffAvatar;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Identity.Api.Endpoints.Users.RemoveStaffAvatar;

internal static class RemoveStaffAvatarEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{userId:guid}/avatar", Handle)
            .WithPermissionAction(PermissionActionMetadata.Edit) // undoes an edit, spec identity/003 R-5
            .WithName("removeStaffAvatar")
            .WithSummary("Remove a manager's avatar")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(Guid userId, ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RemoveStaffAvatarCommand(userId), cancellationToken);
        return result.Status == Ardalis.Result.ResultStatus.Ok ? TypedResults.NoContent() : result.ToProblem(http);
    }
}
