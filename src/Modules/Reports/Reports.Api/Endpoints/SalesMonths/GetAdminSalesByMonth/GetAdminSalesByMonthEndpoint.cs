using Reports.Application.Features.SalesMonths.Queries.GetSalesByMonth;

namespace Reports.Api.Endpoints.SalesMonths.GetAdminSalesByMonth;

internal static class GetAdminSalesByMonthEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("by-month", Handle)
            .WithName("getAdminSalesByMonth").RequireRateLimiting("HeavyOperation")
            .WithSummary("Quantity and turnover of products by month")
            .WithDescription("`product`: words of the product name, all must match. `buyer`: a buyer key from `GET buyers`. Products by total turnover, `pageSize` up to 100 (default 50). Turnover is summed per currency.")
            .Produces<SalesByMonthDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? product = null, [FromQuery] string? buyer = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetSalesByMonthQuery(product, buyer, page ?? 1, pageSize ?? 50), cancellationToken))
            .ToHttpResult(http);
}
