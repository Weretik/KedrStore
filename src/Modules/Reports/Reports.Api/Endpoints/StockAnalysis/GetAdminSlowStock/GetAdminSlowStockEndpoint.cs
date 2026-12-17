using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminSlowStock;

internal static class GetAdminSlowStockEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("slow", Handle)
            .WithName("getAdminSlowStock").RequireRateLimiting("HeavyOperation")
            .WithSummary("Slow stock («Залежі»): cards, trend and the page of codes")
            .WithDescription("`month`: `YYYY-MM`, default the newest whole movement month. `mode`: `noSales` (default; stock and no sale for at least `minMonths` = 3, 6 or 12) or `overYear` (more stock than 12 months of sales). `group`: a movement group. `search`: every word in the name or the code. `page` from 1, `pageSize` 25, 50 (default) or 100. «Під замовлення» codes are never slow.")
            .Produces<SlowStockDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery] string? mode = null, [FromQuery] int? minMonths = null,
        [FromQuery] string? group = null, [FromQuery] string? search = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetSlowStockQuery(StockMonthParameter.Parse(month),
                QueryEnum.Parse(mode, SlowMode.NoSales), minMonths ?? 3, group, search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
