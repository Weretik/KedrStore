using Catalog.Application.Features.Warehouses.Queries.GetProductWarehouseStocks;
using Catalog.Contracts.Warehouses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.Warehouses.GetAdminProductWarehouseStocks;

internal static class GetAdminProductWarehouseStocksEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminProductWarehouseStocks")
            .WithSummary("Get the stock by warehouse of the given products")
            .WithDescription("Spec catalog/017 WS-06. `productIds` repeats, up to 200. Each asked product comes back once, with only the warehouses that hold it, the largest quantity first.")
            .Produces<ProductWarehouseStocksDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle([FromQuery] int[] productIds, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new GetProductWarehouseStocksQuery(productIds), cancellationToken)).ToHttpResult(http);
}
