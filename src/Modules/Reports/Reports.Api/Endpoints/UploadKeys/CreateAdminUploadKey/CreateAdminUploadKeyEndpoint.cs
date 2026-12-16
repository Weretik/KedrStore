using Reports.Application.Features.UploadKeys.Commands.CreateUploadKey;

namespace Reports.Api.Endpoints.UploadKeys.CreateAdminUploadKey;

internal static class CreateAdminUploadKeyEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", Handle)
            .WithName("createAdminUploadKey")
            .WithSummary("Make a new upload key; the earlier key stops working")
            .WithDescription("The answer holds the whole key once; only its hash is stored. Each call makes another key, so a repeat only replaces the key again.")
            .Produces<CreatedUploadKeyDto>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new CreateUploadKeyCommand(), cancellationToken)).ToHttpResult(http);
}
