using Reports.Api.Endpoints.SalesUploads.UploadAdminSalesFile;
using Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;
using Reports.Application.Features.SalesUploads.Shared;
using Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;
using Reports.Domain.SalesUploads;

namespace Reports.Api.Endpoints.SalesUploads.UploadSalesFileByKey;

/// <summary>
/// R-12, R-13: the same upload as the admin page, for a script on the owner's computer. No session: the header
/// <c>X-Reports-Key</c> carries the upload key, which can do nothing but upload and follow its uploads.
/// </summary>
internal static class UploadSalesFileByKeyEndpoint
{
    public const string KeyHeader = "X-Reports-Key";

    public static RouteHandlerBuilder Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("api/reports/sales/months", Handle)
            .AllowAnonymous()
            .RequireRateLimiting("Upload")
            .WithTags("Reports")
            .WithName("uploadSalesFileByKey")
            .WithSummary("Queue the 1C sales report with the upload key")
            .WithDescription("Header `X-Reports-Key` (made in the admin «Звіти → Завантаження продажів»), multipart `file` (.xlsx up to 20 MB). The same work and answer as `uploadAdminSalesFile`: 202 with the upload «в черзі»; follow it with `getSalesUploadByKey`. 401 for a missing, unknown or revoked key.")
            .WithMetadata(
                new RequestSizeLimitAttribute(UploadAdminSalesFileEndpoint.RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = UploadAdminSalesFileEndpoint.RequestLimit })
            .DisableAntiforgery()
            .Produces<SalesUploadDto>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    private static async Task<IResult> Handle(IFormFile? file, [FromHeader(Name = KeyHeader)] string? key,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var allowed = await sender.Send(new CheckUploadKeyCommand(key), cancellationToken);
        if (!allowed.IsSuccess)
            return allowed.ToHttpResult(http);

        var upload = file is null ? null! : new SalesReportUpload(file.FileName, file.Length, file.OpenReadStream);
        var result = await sender.Send(new QueueSalesUploadCommand(upload, SalesUploadSource.Key), cancellationToken);
        return result.IsSuccess
            ? Results.Json(result.Value, statusCode: StatusCodes.Status202Accepted)
            : result.ToProblem(http);
    }
}
