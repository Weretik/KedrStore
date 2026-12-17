using Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

namespace Reports.Api.Endpoints.Insights.GetAdminBuyerSuggestions;

internal static class GetAdminBuyerSuggestionsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("buyer-suggestions", Handle)
            .WithName("getAdminSalesBuyerSuggestions").RequireRateLimiting("HeavyOperation")
            .WithSummary("What else to offer a buyer, from what similar buyers take")
            .WithDescription("`buyer`: the buyer's key from the buyers list. Over the 12 newest stored months in dollars: similar buyers took at least half of this buyer's products (the 20 closest); suggestions are products at least two of them took and this buyer did not, with the median dollars a month they spend on it (at most 50); stopped products were taken in at least 3 months but in neither of the last 2 stored months (at most 20). 404 when the buyer bought nothing in dollars in those months.")
            .Produces<BuyerSuggestionsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // A missing buyer binds as empty; the validator answers it with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? buyer = null)
        => (await sender.Send(new GetBuyerSuggestionsQuery(buyer ?? string.Empty), cancellationToken))
            .ToHttpResult(http);
}
