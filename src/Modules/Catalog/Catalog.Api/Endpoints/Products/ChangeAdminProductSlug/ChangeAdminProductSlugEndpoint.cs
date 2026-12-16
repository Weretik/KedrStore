using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.Slugs.Commands.ChangeSlug;
using Catalog.Contracts.Slugs;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Products.ChangeAdminProductSlug;

internal static class ChangeAdminProductSlugEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/slug", Handle)
            .WithName("changeAdminProductSlug")
            .WithSummary("Set or regenerate a product slug")
            .WithDescription("The previous slug moves to history and keeps resolving to this product. A slug used now or before by another product is rejected. Repeating the same request is safe.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<ChangeSlugResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] ChangeSlugRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(ChangeSlugCommand.ForProduct(id, request), cancellationToken);
        return result.ToHttpResult(http);
    }
}
