using Reports.Api.Endpoints.Deviations;
using Reports.Application.Features.Comparison;
using Reports.Application.Features.Overview.Queries.GetSalesOverview;

namespace Reports.Api.Endpoints.Overview.GetAdminSalesOverview;

internal static class GetAdminSalesOverviewEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("overview", Handle)
            .WithName("getAdminSalesOverview").RequireRateLimiting("HeavyOperation")
            .WithSummary("The month at a glance in dollars")
            .WithDescription("`month`: any day of a stored month. `base`: `usual` (default) or `lastYear`: what the growth and decline are measured against. Turnover, buyers, products and the average check against «зазвичай» and the same month last year; the dollar turnover of every stored month; the products and buyers that gave the most growth and decline; regular buyers who bought nothing this month; new buyers.")
            .Produces<SalesOverviewDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // A missing month binds as default and an unknown base as 0; the validator answers both with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? month = null, [FromQuery] string? @base = null)
        => (await sender.Send(new GetSalesOverviewQuery(month ?? default, DeviationsEndpoints.Parse(@base, ComparisonBase.Usual)), cancellationToken))
            .ToHttpResult(http);
}
