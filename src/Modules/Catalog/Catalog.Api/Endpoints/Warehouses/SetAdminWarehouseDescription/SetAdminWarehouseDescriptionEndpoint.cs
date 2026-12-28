using Catalog.Application.Features.Warehouses.Commands.SetWarehouseDescription;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.Warehouses.SetAdminWarehouseDescription;

internal static class SetAdminWarehouseDescriptionEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{warehouseId}/description", Handle)
            .WithName("setAdminWarehouseDescription")
            .WithSummary("Set or clear a warehouse's description")
            .WithDescription("Spec catalog/017 WS-02. The description is ours: the 1C sync never changes it. 404 for a warehouse 1C no longer sends.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle([FromRoute] string warehouseId,
        [FromBody] SetAdminWarehouseDescriptionRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new SetWarehouseDescriptionCommand(warehouseId, request.Description), cancellationToken))
            .ToHttpResult(http);
}
