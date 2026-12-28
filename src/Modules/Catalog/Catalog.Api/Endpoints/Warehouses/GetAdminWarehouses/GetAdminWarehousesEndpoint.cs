using Catalog.Application.Features.Warehouses.Queries.GetWarehouses;
using Catalog.Contracts.Warehouses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.Warehouses.GetAdminWarehouses;

internal static class GetAdminWarehousesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminWarehouses")
            .WithSummary("List the 1C warehouses with our descriptions")
            .WithDescription("Spec catalog/017. The warehouses 1C has now, by name, with the description staff wrote and the number of products each holds; about twenty rows, no paging.")
            .Produces<AdminWarehouseListDto>()
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetWarehousesQuery(), cancellationToken)).ToHttpResult(http);
}
