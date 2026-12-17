using Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockProduct;

internal static class GetAdminStockProductEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("products/{code}", Handle)
            .WithName("getAdminStockProduct").RequireRateLimiting("HeavyOperation")
            .WithSummary("One 1C code's stock block: figures, status, recommendation, 24 months and buyers")
            .WithDescription("`code`: the 1C code (the Admin product id). `month`: `YYYY-MM`, default the newest whole movement month. Status `toOrder`, `slow`, `overYear`, `overbought`, `underbought` or `normal`; recommendation `doNotBuy`, `keepMinimum`, `sellOff`, `offer` or `none`. 404 when the code has no movement and no sale, or no whole movement month is stored.")
            .Produces<StockProductDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(string code, ISender sender, HttpContext http,
        CancellationToken cancellationToken, [FromQuery] string? month = null)
        => (await sender.Send(new GetStockProductQuery(code, StockMonthParameter.Parse(month)), cancellationToken))
            .ToHttpResult(http);
}
