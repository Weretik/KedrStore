using Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;
using Reports.Application.Features.SalesUploads.Shared;

namespace Reports.Api.Endpoints.SalesUploads.GetAdminSalesUpload;

internal static class GetAdminSalesUploadEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("uploads/{id:guid}", Handle)
            .WithName("getAdminSalesUpload")
            .WithSummary("One sales upload with its status, result or reason")
            .Produces<SalesUploadDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new GetSalesUploadQuery(id), cancellationToken)).ToHttpResult(http);
}
