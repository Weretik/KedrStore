using Reports.Application.Features.Insights.Queries.GetSalesSeasonality;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.Insights.GetAdminSeasonality;

internal static class GetAdminSeasonalityEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("seasonality", Handle)
            .WithName("getAdminSalesSeasonality").RequireRateLimiting("HeavyOperation")
            .WithSummary("When each product sells best over the year in dollars")
            .WithDescription("`onlySeasonal`: true (default) lists the seasonal products only. `search`: every word in the name or the Admin code. `page` from 1, `pageSize` 25, 50 (default) or 100. Every whole stored month counts (a running month is left out). A month's index is its dollars, averaged over the years, over the year's monthly mean; a product is seasonal with at least 12 whole months stored, sales in at least 4 of them and a month of 1.30 or more. The peak is the two neighbouring months with the highest indexes; `buyBefore` is the month before it. `soon`: seasonal products whose peak starts in the two months after the newest stored month. Months are 1–12. With fewer than 12 whole months `enoughData` is false and the lists are empty.")
            .Produces<SeasonalityDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] bool? onlySeasonal = null, [FromQuery] string? search = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetSalesSeasonalityQuery(onlySeasonal ?? true, search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
