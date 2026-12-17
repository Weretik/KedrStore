using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockForecast;

internal static class GetAdminStockForecastEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("forecast", Handle)
            .WithName("getAdminStockForecast").RequireRateLimiting("HeavyOperation")
            .WithSummary("What to buy («Що закупити») for a month, with the seasonality")
            .WithDescription("`month`: `YYYY-MM`, the month to buy for (default: the month after the newest whole movement month); the base is the newest whole movement month before it. `cover`: 1 (default), 2 or 3 months of need. Stock now is the end of the newest stored month, a running month included. `group`, `search`, `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<StockForecastDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery] int? cover = null, [FromQuery] string? group = null,
        [FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetStockForecastQuery(StockMonthParameter.Parse(month), cover ?? 1, group, search,
                page ?? 1, pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
