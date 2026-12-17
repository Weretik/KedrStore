using Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.StockData.GetAdminStockCodeLinks;

internal static class GetAdminStockCodeLinksEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("code-links", Handle)
            .WithName("getAdminStockCodeLinks").RequireRateLimiting("HeavyOperation")
            .WithSummary("Sales product names without a 1C code, with suggestions")
            .WithDescription("Names that neither a manual code link, the product link nor the same movement name resolve, not marked «Не товар»; by dollars, biggest first. Up to 3 suggestions from the movement names with `score` 0–100 and `verdict`: `same`, `otherSize`, `otherColour` or `extraWord`. `search`: every word in the name. `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<CodeLinksPageDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetCodeLinksQuery(search, page ?? 1, pageSize ?? InsightPaging.DefaultPageSize),
            cancellationToken)).ToHttpResult(http);
}
