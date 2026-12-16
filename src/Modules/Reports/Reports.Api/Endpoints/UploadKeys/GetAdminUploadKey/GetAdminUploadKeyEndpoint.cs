using Reports.Application.Features.UploadKeys.Queries.GetUploadKey;

namespace Reports.Api.Endpoints.UploadKeys.GetAdminUploadKey;

internal static class GetAdminUploadKeyEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminUploadKey")
            .WithSummary("Whether an upload key works now, with its prefix and dates")
            .Produces<UploadKeyDto>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetUploadKeyQuery(), cancellationToken)).ToHttpResult(http);
}
