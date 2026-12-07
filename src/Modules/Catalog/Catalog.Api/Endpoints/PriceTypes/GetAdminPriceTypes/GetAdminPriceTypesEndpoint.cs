using Catalog.Application.Features.PriceTypes.Queries.GetPriceTypes;
using Catalog.Contracts.Pricing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.PriceTypes.GetAdminPriceTypes;

internal static class GetAdminPriceTypesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminPriceTypes")
            .WithSummary("List the 1C price types with their currencies")
            .WithDescription("Spec sales/010. Policy CanManageProducts (Manager, Seo, and Admin). Every price type by code with its currency, `UAH` or `USD`; about fifteen rows, no paging.")
            .Produces<IReadOnlyList<AdminPriceTypeDto>>()
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetPriceTypesQuery(), cancellationToken)).ToHttpResult(http);
}
