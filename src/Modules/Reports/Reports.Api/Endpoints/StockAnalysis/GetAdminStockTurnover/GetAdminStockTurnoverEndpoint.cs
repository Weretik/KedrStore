using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockTurnover;

internal static class GetAdminStockTurnoverEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("turnover", Handle)
            .WithName("getAdminStockTurnover").RequireRateLimiting("HeavyOperation")
            .WithSummary("Turnover («Оборотність»): the store's and each group's months of stock")
            .WithDescription("`month`: `YYYY-MM`, default the newest whole movement month. Groups with the longest cover first (stock without sales before all). `search`: words in the group name. `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<StockTurnoverDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery] string? search = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetStockTurnoverQuery(StockMonthParameter.Parse(month), search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
