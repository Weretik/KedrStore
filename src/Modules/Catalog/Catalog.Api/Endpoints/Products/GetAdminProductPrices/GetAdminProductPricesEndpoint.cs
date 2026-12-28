using BuildingBlocks.Api.Authorization;
using Catalog.Application.Features.Products.Queries.GetAdminProductPrices;
using Catalog.Contracts.Pricing;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.Products.GetAdminProductPrices;

internal static class GetAdminProductPricesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{productId:int}/prices", Handle)
            .WithName("getAdminProductPrices")
            .WithSummary("Get every price of a product")
            .WithDescription("Spec catalog/017 WS-08. One row for each price type that has a price, by type code, each in its own currency. The purchase price (`Catalog:Pricing:PurchasePriceTypeId`) is left out unless the caller has `extra.purchase-prices`.")
            .Produces<IReadOnlyList<AdminProductPriceDto>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle([FromRoute] int productId, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
    {
        var purchase = await http.HasAnyPermissionAsync(PermissionCodes.Specials.PurchasePrices);
        return (await sender.Send(new GetAdminProductPricesQuery(productId, purchase), cancellationToken)).ToHttpResult(http);
    }
}
