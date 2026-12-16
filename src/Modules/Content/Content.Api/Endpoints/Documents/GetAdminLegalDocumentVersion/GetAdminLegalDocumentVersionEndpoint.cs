using Content.Application.Features.Documents.Queries.GetLegalDocumentVersion;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Documents.Shared;

namespace Content.Api.Endpoints.Documents.GetAdminLegalDocumentVersion;

internal static class GetAdminLegalDocumentVersionEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("versions/{id:long}", Handle)
            .WithName("getAdminLegalDocumentVersion")
            .WithSummary("Get one edition with both texts")
            .WithDescription("Access by the section permission (spec identity/003).")
            .Produces<LegalDocumentVersionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] long id, ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetLegalDocumentVersionQuery(id), cancellationToken))
            .Map(LegalDocumentResponseMapper.ToResponse)
            .ToHttpResult(http);
}
