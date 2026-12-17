using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockAbc;

internal static class GetAdminStockAbcEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("abc", Handle)
            .WithName("getAdminStockAbc").RequireRateLimiting("HeavyOperation")
            .WithSummary("Products: importance × stability (ABC over 12 months, stability over 24)")
            .WithDescription("`month`: `YYYY-MM`, default the newest whole movement month. `class`: `A`, `B` or `C`; `stability`: `even`, `jumps` or `rare` (default: all). The 3×3 matrix counts every code. `group`, `search`, `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<StockAbcDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // Unknown values become 0, which the validator answers with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null, [FromQuery(Name = "class")] string? @class = null,
        [FromQuery] string? stability = null, [FromQuery] string? group = null, [FromQuery] string? search = null,
        [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetStockAbcQuery(StockMonthParameter.Parse(month),
                string.IsNullOrWhiteSpace(@class) ? null : QueryEnum.Parse(@class, default(StockClass)),
                string.IsNullOrWhiteSpace(stability) ? null : QueryEnum.Parse(stability, default(Stability)),
                group, search, page ?? 1, pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
