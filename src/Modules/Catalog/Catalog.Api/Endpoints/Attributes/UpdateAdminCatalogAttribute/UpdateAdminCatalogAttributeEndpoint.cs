using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.Attributes.Commands.UpdateCatalogAttribute;
using Catalog.Contracts.Attributes;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Attributes.UpdateAdminCatalogAttribute;

internal static class UpdateAdminCatalogAttributeEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}", Handle)
            .WithName("updateAdminCatalogAttribute")
            .WithSummary("Edit an attribute (Admin)")
            .WithDescription("Names, filter flag, and order. The dictionary import no longer changes the attribute.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<AdminCatalogAttributeDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] UpdateCatalogAttributeRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new UpdateCatalogAttributeCommand(id, request), cancellationToken)).ToHttpResult(http);
}
