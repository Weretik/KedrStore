using Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;
using Catalog.Contracts.Pricing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.PriceTypes.SetAdminPriceTypeCurrency;

internal static class SetAdminPriceTypeCurrencyEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{priceTypeId:int}/currency", Handle)
            .WithName("setAdminPriceTypeCurrency")
            .WithSummary("Set a price type's currency and re-stamp its prices")
            .WithDescription("Spec sales/010 R-02. Policy CanManageProducts (Manager, Seo, and Admin). Sets the currency (`UAH` or `USD`) and moves every price of the type to it in the same transaction; nothing is converted. The 1C sync never changes it. 409 for the site's retail price type (`Catalog:Pricing:RetailPriceTypeId`), which stays UAH. Setting the same currency again changes nothing.")
            .Produces<AdminPriceTypeDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle([FromRoute] int priceTypeId,
        [FromBody] SetAdminPriceTypeCurrencyRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new SetPriceTypeCurrencyCommand(priceTypeId, request.Currency), cancellationToken))
            .ToHttpResult(http);
}
