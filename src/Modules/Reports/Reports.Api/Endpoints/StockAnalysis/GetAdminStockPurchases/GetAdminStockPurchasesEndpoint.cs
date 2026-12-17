using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockPurchases;

internal static class GetAdminStockPurchasesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("purchases", Handle)
            .WithName("getAdminStockPurchases").RequireRateLimiting("HeavyOperation")
            .WithSummary("Purchases («Закупки»): overbought, underbought and to-order codes")
            .WithDescription("`month`: `YYYY-MM`, default the newest whole movement month. `kind`: `over` (default), `under` or `toOrder`; the cards count all three, only the chosen list is filled. `group`, `search`, `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<StockPurchasesDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery] string? kind = null, [FromQuery] string? group = null,
        [FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetStockPurchasesQuery(StockMonthParameter.Parse(month),
                QueryEnum.Parse(kind, PurchaseKind.Over), group, search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
