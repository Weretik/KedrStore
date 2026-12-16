using Reports.Application.Features.SalesMonths.Queries.GetSalesBuyers;

namespace Reports.Api.Endpoints.SalesMonths.GetAdminSalesBuyers;

internal static class GetAdminSalesBuyersEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("buyers", Handle)
            .WithName("getAdminSalesBuyers")
            .WithSummary("Buyers of the uploaded reports, for the buyer filter")
            .Produces<IReadOnlyList<SalesBuyerDto>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? search = null, [FromQuery] int? limit = null)
        => (await sender.Send(new GetSalesBuyersQuery(search, limit ?? 30), cancellationToken)).ToHttpResult(http);
}
