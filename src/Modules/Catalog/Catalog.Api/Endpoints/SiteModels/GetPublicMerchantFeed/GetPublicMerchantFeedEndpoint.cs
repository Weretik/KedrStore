using Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;
using Catalog.Contracts.SiteModels.Public;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.SiteModels.GetPublicMerchantFeed;

internal static class GetPublicMerchantFeedEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("merchant-feed", Handle)
            .WithName("getPublicMerchantFeed")
            .WithSummary("Products for the Google Merchant feed")
            .WithDescription("Every on-site product with a retail price and a photo, outside categories closed from search, ordered by 1C code. `description` is the model text the admin wrote (search, short, then full description) and is empty when none is written; `modelSlug` and `selection` give the page that shows the product. The whole catalogue in one answer, so the site caches it.")
            .Produces<PublicMerchantFeedDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .RequireRateLimiting("HeavyOperation");

    private static async Task<IResult> Handle(
        [FromRoute] string lang, ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetPublicMerchantFeedQuery(lang), cancellationToken)).ToHttpResult(http);
}
