using Reports.Application.Features.StockUploads.Queries.GetStockUploads;
using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Api.Endpoints.StockData.GetAdminStockUploads;

internal static class GetAdminStockUploadsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("uploads", Handle)
            .WithName("getAdminStockUploads")
            .WithSummary("The 20 newest movement file uploads with their status and result")
            .Produces<IReadOnlyList<StockUploadDto>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetStockUploadsQuery(), cancellationToken)).ToHttpResult(http);
}
