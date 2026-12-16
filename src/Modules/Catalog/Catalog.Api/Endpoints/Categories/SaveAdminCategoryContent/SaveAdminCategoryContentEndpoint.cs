using BuildingBlocks.Api.Authorization;
using System.Security.Claims;
using Catalog.Application.Features.Categories.Commands.SaveCategoryContent;
using Catalog.Contracts.Category;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Categories.SaveAdminCategoryContent;

internal static class SaveAdminCategoryContentEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/content/{lang}", Handle)
            .WithName("saveAdminCategoryContent")
            .WithSummary("Replace the SEO text and FAQ of a category in one language")
            .WithDescription("Full replacement: empty fields clear them and the FAQ list replaces the stored one. `bodyHtml` is sanitized to p, br, strong, em, ul, ol, li, h2, h3, and a[href] (http, https, or a path starting with `/`); everything else is removed. Repeating the same request is safe.")
            .RequireAnyPermission(PermissionCodes.Specials.SiteStructure)
            .Produces<AdminCategoryContentItem>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromRoute] string lang, [FromBody] SaveCategoryContentRequest request,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var userId = http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? http.User.Identity?.Name ?? string.Empty;
        var result = await sender.Send(new SaveCategoryContentCommand(id, lang, request, userId), cancellationToken);
        return result.ToHttpResult(http);
    }
}
