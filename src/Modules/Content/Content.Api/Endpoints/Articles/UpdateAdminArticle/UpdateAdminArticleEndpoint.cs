using BuildingBlocks.Api.Authorization;
using Content.Application.Features.Articles.Commands.UpdateArticle;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Articles.Shared;

namespace Content.Api.Endpoints.Articles.UpdateAdminArticle;

internal static class UpdateAdminArticleEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:long}", Handle)
            .WithName("updateAdminArticle")
            .WithSummary("Replace an article's slug, date, publication flag, and both texts")
            .WithDescription("Full replacement; `slug` is required and must not belong to another article. Changing `slug`, `seoTitle` or `metaDescription` takes the SEO administrator; anyone else sends them as they are stored. Repeating it is safe.")
            .Produces<AdminArticleResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(
        [FromRoute] long id, [FromBody] SaveArticleRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var canEditSeo = await http.HasAnyPermissionAsync(PermissionCodes.Specials.Seo);
        return (await sender.Send(new UpdateArticleCommand(id, ArticleResponseMapper.ToInput(request), canEditSeo), cancellationToken))
            .Map(ArticleResponseMapper.ToResponse)
            .ToHttpResult(http);
    }
}
