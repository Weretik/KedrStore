using Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;
using Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;

namespace Reports.Api.Endpoints.SalesMonths.UploadSalesMonthsByKey;

/// <summary>
/// R-12: the same upload as the admin page, for a script on the owner's computer. No session: the header
/// <c>X-Reports-Key</c> carries the upload key, which can do nothing but this.
/// </summary>
internal static class UploadSalesMonthsByKeyEndpoint
{
    public const string KeyHeader = "X-Reports-Key";
    private const long RequestLimit = UploadSalesMonthValidator.MaxUploadBytes + 64 * 1024;

    public static RouteHandlerBuilder Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("api/reports/sales/months", Handle)
            .AllowAnonymous()
            .RequireRateLimiting("Upload")
            .WithTags("Reports")
            .WithName("uploadSalesMonthsByKey")
            .WithSummary("Store the months of the 1C sales report with the upload key")
            .WithDescription("Header `X-Reports-Key` (made in the admin «Звіти → Завантаження продажів»), multipart `file` (.xlsx up to 20 MB). The same work and answer as `uploadAdminSalesMonth`. 401 for a missing, unknown or revoked key.")
            .WithMetadata(
                new RequestSizeLimitAttribute(RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = RequestLimit })
            .DisableAntiforgery()
            .Produces<UploadSalesMonthResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    private static async Task<IResult> Handle(IFormFile? file, [FromHeader(Name = KeyHeader)] string? key,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var allowed = await sender.Send(new CheckUploadKeyCommand(key), cancellationToken);
        if (!allowed.IsSuccess)
            return allowed.ToHttpResult(http);

        var upload = file is null ? null! : new SalesReportUpload(file.FileName, file.Length, file.OpenReadStream);
        return (await sender.Send(new UploadSalesMonthCommand(upload), cancellationToken)).ToHttpResult(http);
    }
}
