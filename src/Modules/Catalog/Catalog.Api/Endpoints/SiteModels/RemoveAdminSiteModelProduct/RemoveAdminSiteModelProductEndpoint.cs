using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.SiteModels.Commands.RemoveSiteModelProduct;
using Catalog.Contracts.SiteModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.SiteModels.RemoveAdminSiteModelProduct;

internal static class RemoveAdminSiteModelProductEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{id:int}/products/{productId:int}", Handle)
            .WithPermissionAction(PermissionActionMetadata.Edit) // undoes an edit, spec identity/003 R-5
            .WithName("removeAdminSiteModelProduct")
            .WithSummary("Take a product out of a model")
            .WithDescription("The product is pinned out of models, so automation does not put it back.")
            .Produces<SiteModelDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromRoute] int productId, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new RemoveSiteModelProductCommand(id, productId), cancellationToken)).ToHttpResult(http);
}
