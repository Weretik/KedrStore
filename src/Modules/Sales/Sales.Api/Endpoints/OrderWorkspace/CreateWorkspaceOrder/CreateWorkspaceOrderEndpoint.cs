using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Features.OrderWorkspace.Commands.CreateWorkspaceOrder;
using Sales.Api.Endpoints.OrderWorkspace.Shared;
using Sales.Application.Abstractions.Workspace.Orders;
namespace Sales.Api.Endpoints.OrderWorkspace.CreateWorkspaceOrder;

internal static class CreateWorkspaceOrderEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("orders", Handle)
            .WithName("createAdminWorkspaceOrder")
            .WithSummary("Create the priced orders of a checkout, one per currency, each with a pending 1C sync")
            .WithDescription("Spec sales/010 R-04. Policy CanManageOrders. Header `Idempotency-Key` (UUID). Lines priced in hryvnias and in dollars become two orders in one transaction, hryvnias first, each sent to 1C on its own; `orders` lists them and the top-level fields describe the first. The same key with the same data returns every order of the checkout (200); with other data 409 `idempotency_conflict`; a changed quote 409 `quote_changed` with the fresh `quote`.")
            .Produces<WorkspaceCreatedOrder>(StatusCodes.Status201Created)
            .Produces<WorkspaceCreatedOrder>();

    // A missing key binds as empty, as it did in the controller; the validator answers 400.
    private static async Task<IResult> Handle(
        [FromBody] WorkspaceCreateOrderRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey = null)
    {
        var result = await sender.Send(
            new CreateWorkspaceOrderCommand(request, idempotencyKey ?? Guid.Empty), cancellationToken);
        if (!result.IsSuccess) return result.ToProblem(http);

        var created = result.Value;
        if (created.Conflict is not null) return created.Conflict.ToProblem(http);
        return created.Replay
            ? TypedResults.Ok(created.Order)
            : TypedResults.Json(created.Order, statusCode: StatusCodes.Status201Created);
    }
}
