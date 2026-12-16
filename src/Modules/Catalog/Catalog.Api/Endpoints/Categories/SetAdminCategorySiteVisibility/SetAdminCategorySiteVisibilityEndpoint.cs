using BuildingBlocks.Api.Authorization;
using System.Security.Claims;
using Catalog.Application.Features.Categories.Commands.SetCategorySiteVisibility;
using Catalog.Contracts.Category;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Categories.SetAdminCategorySiteVisibility;

internal static class SetAdminCategorySiteVisibilityEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/site-visibility", Handle)
            .WithName("setAdminCategorySiteVisibility")
            .WithSummary("Show or hide a category on the site")
            .WithDescription("Spec catalog/007 R-18. Hiding hides every subcategory too; showing shows every subcategory and every parent. A hidden category and its products leave the public site, «Вітрина сайту», «Моделі», and the counts of «Огляд». The 1C sync never changes the mark; a new category takes its parent's. The Cosmos import root is never shown. Repeating the same request is safe.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<CategorySiteVisibilityResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] SetCategorySiteVisibilityRequest request, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SetCategorySiteVisibilityCommand(id, request.IsShownOnSite), cancellationToken);
        return result.ToHttpResult(http);
    }
}
