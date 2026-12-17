using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockDiscrepancies;

internal static class GetAdminStockDiscrepanciesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("discrepancies", Handle)
            .WithName("getAdminStockDiscrepancies").RequireRateLimiting("HeavyOperation")
            .WithSummary("Discrepancies («Розбіжності») between the movement «Расход» and the sold quantity")
            .WithDescription("`month`: `YYYY-MM`, default the newest whole movement month. `direction`: `all` (default), `moreOut` or `moreSold`. `group`, `search`, `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<StockDiscrepanciesDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery] string? direction = null, [FromQuery] string? group = null,
        [FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetStockDiscrepanciesQuery(StockMonthParameter.Parse(month),
                QueryEnum.Parse(direction, DiscrepancyDirection.All), group, search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
