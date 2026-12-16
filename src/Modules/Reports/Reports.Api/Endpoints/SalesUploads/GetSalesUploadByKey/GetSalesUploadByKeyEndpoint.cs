using Reports.Api.Endpoints.SalesUploads.UploadSalesFileByKey;
using Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;
using Reports.Application.Features.SalesUploads.Shared;
using Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;

namespace Reports.Api.Endpoints.SalesUploads.GetSalesUploadByKey;

/// <summary>R-13: the script follows its upload with the same key until it is «готово» or «помилка».</summary>
internal static class GetSalesUploadByKeyEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("api/reports/sales/uploads/{id:guid}", Handle)
            .AllowAnonymous()
            .RequireRateLimiting("PublicRead")
            .WithTags("Reports")
            .WithName("getSalesUploadByKey")
            .WithSummary("Status of a sales upload, with the upload key")
            .WithDescription("Header `X-Reports-Key`. The upload with its status (queued, processing, done, failed), its result when done and the reason when failed. 401 for a missing, unknown or revoked key; 404 for an unknown upload.")
            .Produces<SalesUploadDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, [FromHeader(Name = UploadSalesFileByKeyEndpoint.KeyHeader)] string? key,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var allowed = await sender.Send(new CheckUploadKeyCommand(key), cancellationToken);
        if (!allowed.IsSuccess)
            return allowed.ToHttpResult(http);
        return (await sender.Send(new GetSalesUploadQuery(id), cancellationToken)).ToHttpResult(http);
    }
}
