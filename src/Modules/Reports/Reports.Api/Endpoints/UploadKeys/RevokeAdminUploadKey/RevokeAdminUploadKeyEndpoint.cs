using Reports.Application.Features.UploadKeys.Commands.RevokeUploadKey;

namespace Reports.Api.Endpoints.UploadKeys.RevokeAdminUploadKey;

internal static class RevokeAdminUploadKeyEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("", Handle)
            .WithName("revokeAdminUploadKey")
            .WithSummary("Revoke the upload key; a repeat changes nothing")
            .Produces(StatusCodes.Status200OK);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new RevokeUploadKeyCommand(), cancellationToken)).ToHttpResult(http);
}
