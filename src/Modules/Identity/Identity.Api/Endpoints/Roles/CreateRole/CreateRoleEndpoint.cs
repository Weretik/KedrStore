using Identity.Api.Endpoints.Roles.Shared;
using Identity.Application.Features.Roles.Commands.CreateRole;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles.CreateRole;

internal static class CreateRoleEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", Handle)
            .WithName("createStaffRole")
            .WithSummary("Create a staff role")
            .WithDescription("Permission `system.roles:edit`. A title another role has answers 409, so a repeat creates nothing.")
            .Produces<StaffRoleResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle([FromBody] CreateRoleRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateRoleCommand(request.Title, request.Description, request.CopyFromRoleId), cancellationToken);
        return result.Status == Ardalis.Result.ResultStatus.Ok
            ? TypedResults.Json(StaffRoleResponse.From(result.Value), statusCode: StatusCodes.Status201Created)
            : result.ToProblem(http);
    }
}
