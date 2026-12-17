using Reports.Api.Endpoints.Deviations;
using Reports.Application.Features.Insights.Queries.GetBuyerFlow;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.Insights.GetAdminBuyerFlow;

internal static class GetAdminBuyerFlowEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("buyer-flow", Handle)
            .WithName("getAdminSalesBuyerFlow").RequireRateLimiting("HeavyOperation")
            .WithSummary("New, returned, lost and regular buyers of a period, in dollars")
            .WithDescription("`from`, `to`: any days of the first and last month of a period of whole months (at most 24). `lostAfter`: a buyer is lost after this many months without a purchase, 2–12 (default 3). `group`: `new` (default), `returned`, `lost` or `regular`: the rows of the page, the biggest turnover first. `search`: every word in the name or the code. `page` from 1, `pageSize` 25, 50 (default) or 100. Over every stored month: new — first purchase in the period; returned — bought in the period after a gap of at least `lostAfter` months; lost — became lost in a month of the period that the stored months already show; regular — the rest that bought in the period. 404 when no month of the period is stored.")
            .Produces<BuyerFlowDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // Missing dates bind as default and an unknown group as 0; the validator answers them with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] int? lostAfter = null,
        [FromQuery] string? group = null, [FromQuery] string? search = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetBuyerFlowQuery(from ?? default, to ?? default,
                lostAfter ?? GetBuyerFlowValidator.DefaultLostAfter, DeviationsEndpoints.Parse(group, BuyerFlowGroup.New),
                search, page ?? 1, pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
