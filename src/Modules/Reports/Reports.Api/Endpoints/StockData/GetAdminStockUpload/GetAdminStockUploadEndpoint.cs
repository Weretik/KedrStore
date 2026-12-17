using Reports.Application.Features.StockUploads.Queries.GetStockUpload;
using Reports.Application.Features.StockUploads.Shared;

namespace Reports.Api.Endpoints.StockData.GetAdminStockUpload;

internal static class GetAdminStockUploadEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("uploads/{id:guid}", Handle)
            .WithName("getAdminStockUpload")
            .WithSummary("One movement file upload with its status, result or reason")
            .Produces<StockUploadDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new GetStockUploadQuery(id), cancellationToken)).ToHttpResult(http);
}
