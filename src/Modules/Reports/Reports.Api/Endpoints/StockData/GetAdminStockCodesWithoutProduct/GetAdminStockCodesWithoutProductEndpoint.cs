using Reports.Application.Features.CodeLinks.Queries.GetCodesWithoutProduct;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.StockData.GetAdminStockCodesWithoutProduct;

internal static class GetAdminStockCodesWithoutProductEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("codes-without-product", Handle)
            .WithName("getAdminStockCodesWithoutProduct").RequireRateLimiting("HeavyOperation")
            .WithSummary("Movement codes the Admin catalog does not have")
            .WithDescription("Newest first by the first stored month, without the codes marked «Не потрібен»: code, newest name and group, first month, stock at the end of the newest stored month. `search`: every word in the name or the code. `page` from 1, `pageSize` 25, 50 (default) or 100.")
            .Produces<CodesWithoutProductPageDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetCodesWithoutProductQuery(search, page ?? 1,
            pageSize ?? InsightPaging.DefaultPageSize), cancellationToken)).ToHttpResult(http);
}
