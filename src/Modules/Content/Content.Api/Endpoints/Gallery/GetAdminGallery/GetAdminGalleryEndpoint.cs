using Content.Application.Features.Gallery.Queries.GetAdminGallery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Gallery.Shared;

namespace Content.Api.Endpoints.Gallery.GetAdminGallery;

internal static class GetAdminGalleryEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminGallery")
            .WithSummary("List the gallery cards with previews")
            .WithDescription("Access by the section permission (spec identity/003).")
            .Produces<IReadOnlyList<AdminGalleryItemResponse>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetAdminGalleryQuery(), cancellationToken))
            .Map(GalleryResponseMapper.ToResponse)
            .ToHttpResult(http);
}
