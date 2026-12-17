using Reports.Application.Features.StockAnalysis.Queries.GetStockGroups;

namespace Reports.Api.Endpoints.StockAnalysis.GetAdminStockGroups;

internal static class GetAdminStockGroupsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("groups", Handle)
            .WithName("getAdminStockGroups")
            .WithSummary("The groups of the movement report with their number of codes")
            .WithDescription("Each code counts in the group of its newest movement row; by name.")
            .Produces<IReadOnlyList<StockGroupDto>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetStockGroupsQuery(), cancellationToken)).ToHttpResult(http);
}
