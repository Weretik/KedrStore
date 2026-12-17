using Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

namespace Reports.Api.Endpoints.SalesMonths.GetAdminSalesMonths;

internal static class GetAdminSalesMonthsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("months", Handle)
            .WithName("getAdminSalesMonths").RequireRateLimiting("HeavyOperation")
            .WithSummary("Uploaded months of the sales report with their totals, newest first")
            .Produces<IReadOnlyList<SalesMonthDto>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetSalesMonthsQuery(), cancellationToken)).ToHttpResult(http);
}
