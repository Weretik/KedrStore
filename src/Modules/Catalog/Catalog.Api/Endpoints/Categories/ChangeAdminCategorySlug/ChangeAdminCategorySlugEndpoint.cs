using BuildingBlocks.Api.Authorization;
using System.Security.Claims;
using Catalog.Application.Features.Slugs.Commands.ChangeSlug;
using Catalog.Contracts.Slugs;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Categories.ChangeAdminCategorySlug;

internal static class ChangeAdminCategorySlugEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/slug", Handle)
            .WithName("changeAdminCategorySlug")
            .WithSummary("Set or regenerate a category slug")
            .WithDescription("The previous slug moves to history and keeps resolving to this category. A slug used now or before by another category is rejected. Repeating the same request is safe.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<ChangeSlugResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] ChangeSlugRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(ChangeSlugCommand.ForCategory(id, request), cancellationToken);
        return result.ToHttpResult(http);
    }
}
