using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.SiteModels.Commands.SetSiteModelText;
using Catalog.Contracts.SiteModels;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.SiteModels.SetAdminSiteModelText;

internal static class SetAdminSiteModelTextEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/texts/{language}", Handle)
            .WithName("setAdminSiteModelText")
            .WithSummary("Save the model's texts in one language")
            .WithDescription("All four texts are replaced; a missing or blank text is stored empty. DescriptionHtml keeps paragraphs, headings, lists, links and pictures of the media library. Changing the SEO title or description takes the SEO administrator; anyone else sends them as they are stored.")
            .Produces<SiteModelDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromRoute] string language, [FromBody] SetSiteModelTextRequest request,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var canEditSeo = await http.HasAnyPermissionAsync(PermissionCodes.Specials.Seo);
        return (await sender.Send(new SetSiteModelTextCommand(id, language, request, canEditSeo), cancellationToken))
            .ToHttpResult(http);
    }
}
