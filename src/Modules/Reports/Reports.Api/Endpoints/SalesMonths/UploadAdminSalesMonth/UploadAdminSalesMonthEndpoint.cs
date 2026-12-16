using Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

namespace Reports.Api.Endpoints.SalesMonths.UploadAdminSalesMonth;

internal static class UploadAdminSalesMonthEndpoint
{
    private const long RequestLimit = UploadSalesMonthValidator.MaxUploadBytes + 64 * 1024;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("months", Handle)
            .WithName("uploadAdminSalesMonth").RequireRateLimiting("Upload")
            .WithSummary("Store the months of the 1C sales report «Покупатель - Товар»")
            .WithDescription("Multipart `file` (.xlsx up to 20 MB): the 1C report or the whole «Sale Kedr» spreadsheet downloaded as .xlsx. Every non-empty tab is one month, given by the period in its first rows; a month already stored is replaced, and one month on two tabs is refused. New product and buyer names are linked with the Admin products and clients whose name matches.")
            .WithMetadata(
                new RequestSizeLimitAttribute(RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = RequestLimit })
            // The host's cookie CSRF check covers form posts, so the Minimal API antiforgery check stays off.
            .DisableAntiforgery()
            .Produces<UploadSalesMonthResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    /// <summary>A missing file becomes null, which the validator answers with 400.</summary>
    private static async Task<IResult> Handle(IFormFile? file, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var upload = file is null ? null! : new SalesReportUpload(file.FileName, file.Length, file.OpenReadStream);
        return (await sender.Send(new UploadSalesMonthCommand(upload), cancellationToken)).ToHttpResult(http);
    }
}
