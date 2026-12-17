using Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockSummary;

internal static class GetAdminStockSummaryEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("summary", Handle)
            .WithName("getAdminStockSummary").RequireRateLimiting("ReportRead")
            .WithSummary("Stock summary: tiles, the window series, groups by cover, what to decide and top lists")
            .WithDescription("`month`: `YYYY-MM` (or a date of it), any stored movement month, the running one too; default the newest whole one. Window: the stored whole movement months among the 12 up to it, plus a chosen running month. 404 «Рух товарів ще не завантажено.» or «Цей місяць руху товарів не завантажено.».")
            .Produces<StockSummaryDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? month = null)
        => (await sender.Send(new GetStockSummaryQuery(StockMonthParameter.Parse(month)), cancellationToken))
            .ToHttpResult(http);
}
