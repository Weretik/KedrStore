using Reports.Application.Features.StockUploads.Commands.QueueStockUpload;
using Reports.Application.Features.StockUploads.Shared;
using Reports.Application.Features.Uploads.Files;

namespace Reports.Api.Endpoints.StockData.UploadAdminStockFile;

internal static class UploadAdminStockFileEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("uploads", Handle)
            .WithName("uploadAdminStockFile").RequireRateLimiting("Upload")
            .WithSummary("Queue the 1C movement report «Рух товарів» for processing")
            .WithDescription("Multipart `file` (.xlsx up to 20 MB): one month per non-empty tab, the period `dd.mm.yy - dd.mm.yy` in the tab name or the first rows (a running month such as `01.12.26 - 17.12.26` is allowed). Answers 202 at once with the upload «в черзі»; the background task «Обробка завантажень звітів» stores every month (a stored month is replaced). Follow it with `getAdminStockUpload`.")
            .WithMetadata(
                new RequestSizeLimitAttribute(ReportFileRules.RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = ReportFileRules.RequestLimit })
            // The host's cookie CSRF check covers form posts, so the Minimal API antiforgery check stays off.
            .DisableAntiforgery()
            .Produces<StockUploadDto>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    /// <summary>A missing file becomes null, which the validator answers with 400.</summary>
    private static async Task<IResult> Handle(IFormFile? file, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var upload = file is null ? null! : new ReportFileUpload(file.FileName, file.Length, file.OpenReadStream);
        var result = await sender.Send(new QueueStockUploadCommand(upload), cancellationToken);
        return result.IsSuccess
            ? Results.Json(result.Value, statusCode: StatusCodes.Status202Accepted)
            : result.ToProblem(http);
    }
}
