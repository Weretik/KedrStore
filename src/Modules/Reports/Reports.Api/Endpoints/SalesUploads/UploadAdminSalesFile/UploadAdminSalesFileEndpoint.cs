using Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;
using Reports.Application.Features.SalesUploads.Shared;
using Reports.Domain.SalesUploads;

namespace Reports.Api.Endpoints.SalesUploads.UploadAdminSalesFile;

internal static class UploadAdminSalesFileEndpoint
{
    public const long RequestLimit = QueueSalesUploadValidator.MaxUploadBytes + 64 * 1024;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("months", Handle)
            .WithName("uploadAdminSalesFile").RequireRateLimiting("Upload")
            .WithSummary("Queue the 1C sales report «Покупатель - Товар» for processing")
            .WithDescription("Multipart `file` (.xlsx up to 20 MB): the 1C report or the whole «Sale Kedr» spreadsheet downloaded as .xlsx. Answers 202 at once with the upload «в черзі»; the background task «Обробка завантажень продажів» stores every non-empty tab as one month (a stored month is replaced) and links the names. Follow it with `getAdminSalesUpload`.")
            .WithMetadata(
                new RequestSizeLimitAttribute(RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = RequestLimit })
            // The host's cookie CSRF check covers form posts, so the Minimal API antiforgery check stays off.
            .DisableAntiforgery()
            .Produces<SalesUploadDto>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    /// <summary>A missing file becomes null, which the validator answers with 400.</summary>
    private static async Task<IResult> Handle(IFormFile? file, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var upload = file is null ? null! : new SalesReportUpload(file.FileName, file.Length, file.OpenReadStream);
        var result = await sender.Send(new QueueSalesUploadCommand(upload, SalesUploadSource.Admin), cancellationToken);
        return result.IsSuccess
            ? Results.Json(result.Value, statusCode: StatusCodes.Status202Accepted)
            : result.ToProblem(http);
    }
}
