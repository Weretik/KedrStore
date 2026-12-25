using Catalog.Application.Features.SiteModelDocuments.Commands.UploadSiteModelDocumentFile;
using Catalog.Contracts.SiteModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.SiteModelDocuments.UploadAdminSiteModelDocumentFile;

internal static class UploadAdminSiteModelDocumentFileEndpoint
{
    private const long RequestLimit = UploadSiteModelDocumentFileValidator.MaxUploadBytes + 64 * 1024;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("document-files", Handle)
            .WithName("uploadAdminSiteModelDocumentFile").RequireRateLimiting("Upload")
            .WithSummary("Upload a PDF for a model document")
            .WithDescription("A PDF (checked by content) up to 20 MB. Nothing on the site changes: send `fileId` with the save of the model's documents.")
            .WithMetadata(
                new RequestSizeLimitAttribute(RequestLimit),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = RequestLimit })
            // The host's cookie CSRF check covers form posts, so the Minimal API antiforgery check stays off.
            .DisableAntiforgery()
            .Produces<SiteModelDocumentFileDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> Handle(
        IFormFile? file, ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        // A missing file becomes null, which the validator answers with 400.
        var upload = file is null ? null! : new DocumentUpload(file.FileName, file.Length, file.OpenReadStream);
        return (await sender.Send(new UploadSiteModelDocumentFileCommand(upload), cancellationToken))
            .ToHttpResult(http);
    }
}
