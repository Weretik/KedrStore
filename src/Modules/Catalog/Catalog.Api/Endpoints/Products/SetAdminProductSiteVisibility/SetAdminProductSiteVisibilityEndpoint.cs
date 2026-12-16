using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;
using Catalog.Contracts.Products.SiteVisibility;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Products.SetAdminProductSiteVisibility;

internal static class SetAdminProductSiteVisibilityEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/site-visibility", Handle)
            .WithName("setAdminProductSiteVisibility")
            .WithSummary("Choose whether a product is shown on the site")
            .WithDescription("asOneC follows the 1C flag; shown and hidden win over it, and the 1C sync keeps them. Repeating the same request changes nothing.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<ProductSiteVisibilityDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    /// <summary>Sets «Показувати на сайті» of one product (spec catalog/014).</summary>
    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] SetProductSiteVisibilityRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetProductSiteVisibilityCommand(id, request), cancellationToken);
        return result.ToHttpResult(http);
    }
}
