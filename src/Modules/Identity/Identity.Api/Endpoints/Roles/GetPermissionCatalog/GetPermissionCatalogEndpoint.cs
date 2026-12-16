using Identity.Api.Endpoints.Roles.Shared;
using Identity.Application.Features.Roles.Queries.GetPermissionCatalog;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Identity.Api.Endpoints.Roles.GetPermissionCatalog;

internal static class GetPermissionCatalogEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("catalog", Handle)
            .WithName("getPermissionCatalog")
            .WithSummary("List the sections and special actions a role can be given")
            .WithDescription("Permission `system.roles:view`. Fixed in code, in the order of the Admin menu.")
            .Produces<PermissionCatalogResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPermissionCatalogQuery(), cancellationToken);
        return TypedResults.Ok(PermissionCatalogResponse.From(result.Value));
    }
}
