using Reports.Application.Features.SalesUploads.Queries.GetSalesUploads;
using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Api.Endpoints.SalesUploads.GetAdminSalesUploads;

internal static class GetAdminSalesUploadsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("uploads", Handle)
            .WithName("getAdminSalesUploads")
            .WithSummary("The last 20 sales uploads, newest first, with their status")
            .Produces<IReadOnlyList<SalesUploadDto>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetSalesUploadsQuery(), cancellationToken)).ToHttpResult(http);
}
