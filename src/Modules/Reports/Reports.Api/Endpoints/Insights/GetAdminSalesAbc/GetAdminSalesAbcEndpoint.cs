using Reports.Api.Endpoints.Deviations;
using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Queries.GetSalesAbc;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.Insights.GetAdminSalesAbc;

internal static class GetAdminSalesAbcEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("abc", Handle)
            .WithName("getAdminSalesAbc").RequireRateLimiting("HeavyOperation")
            .WithSummary("ABC classes of products or buyers over a period in dollars")
            .WithDescription("`from`, `to`: any day of the first and the last month, at most 24 months. `subject`: `products` (default) or `buyers`. `class`: `A`, `B` or `C` (default: all). `search`: every word in the name or the Admin code. `page` from 1, `pageSize` 25, 50 (default) or 100. Rows by dollar turnover, biggest first: class A while the share before the row is under 80 %, B under 95 %, C the rest; the class over the same months a year earlier; the summary per class and the pareto curve (up to 200 points). For buyers also the share of the top 10, the next 40 and the rest. Shares are percents. 404 when no month of the period is stored.")
            .Produces<AbcDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // Missing months bind as default and unknown values as 0; the validator answers them with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] string? subject = null,
        [FromQuery(Name = "class")] string? @class = null, [FromQuery] string? search = null,
        [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetSalesAbcQuery(from ?? default, to ?? default,
                DeviationsEndpoints.Parse(subject, DeviationSubject.Products),
                string.IsNullOrWhiteSpace(@class) ? null : DeviationsEndpoints.Parse(@class, default(AbcClass)),
                search, page ?? 1, pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
