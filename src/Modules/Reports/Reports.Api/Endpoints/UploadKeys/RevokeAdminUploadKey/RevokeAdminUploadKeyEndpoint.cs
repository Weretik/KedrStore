using BuildingBlocks.Api.Authorization;
using Reports.Application.Features.UploadKeys.Commands.RevokeUploadKey;

namespace Reports.Api.Endpoints.UploadKeys.RevokeAdminUploadKey;

internal static class RevokeAdminUploadKeyEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("", Handle)
            .WithPermissionAction(PermissionActionMetadata.Edit) // a key change, spec identity/003 R-5
            .WithName("revokeAdminUploadKey")
            .WithSummary("Revoke the upload key; a repeat changes nothing")
            .Produces(StatusCodes.Status200OK);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new RevokeUploadKeyCommand(), cancellationToken)).ToHttpResult(http);
}
