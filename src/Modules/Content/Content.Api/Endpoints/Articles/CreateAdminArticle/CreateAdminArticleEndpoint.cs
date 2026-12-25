using BuildingBlocks.Api.Authorization;
using Content.Application.Features.Articles.Commands.CreateArticle;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Articles.Shared;

namespace Content.Api.Endpoints.Articles.CreateAdminArticle;

internal static class CreateAdminArticleEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", Handle)
            .WithName("createAdminArticle")
            .WithSummary("Create an article")
            .WithDescription("An empty `slug` is generated from the Ukrainian title (KMU-2010 transliteration, `-2`, `-3`… on a clash). `bodyHtml` is sanitized to p, br, strong, em, ul, ol, li, h2, h3, blockquote, and a[href] (http, https, or a path starting with `/`). Only the SEO administrator sends `slug`, `seoTitle` and `metaDescription`; anyone else leaves them empty. Not idempotent: repeating the request creates another article.")
            .Produces<AdminArticleResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(
        [FromBody] SaveArticleRequest request, ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var canEditSeo = await http.HasAnyPermissionAsync(PermissionCodes.Specials.Seo);
        return (await sender.Send(new CreateArticleCommand(ArticleResponseMapper.ToInput(request), canEditSeo), cancellationToken))
            .Map(ArticleResponseMapper.ToResponse)
            .ToHttpResult(http);
    }
}
