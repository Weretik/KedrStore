using Reports.Api.Endpoints.Deviations;
using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Queries.GetYearOverYear;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Api.Endpoints.Insights.GetAdminYearOverYear;

internal static class GetAdminYearOverYearEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("year-over-year", Handle)
            .WithName("getAdminSalesYearOverYear").RequireRateLimiting("HeavyOperation")
            .WithSummary("Products or buyers against the same months last year, in dollars")
            .WithDescription("`from`, `to`: any days of the first and last month of a period of whole months (at most 24). `subject`: `products` (default) or `buyers`. `group`: `growth`, `decline`, `new` or `all` (default): the rows of the page, the biggest change first. `search`: every word in the name or the code. `page` from 1, `pageSize` 25, 50 (default) or 100. The base is the same months a year earlier; a running last month is compared with the same share of last year's month. Without a stored base month only the current turnover is given. 404 when no month of the period is stored.")
            .Produces<YearOverYearDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // Missing dates bind as default and unknown subjects or groups as 0; the validator answers them with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] string? subject = null,
        [FromQuery] string? group = null, [FromQuery] string? search = null, [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetYearOverYearQuery(from ?? default, to ?? default,
                DeviationsEndpoints.Parse(subject, DeviationSubject.Products),
                DeviationsEndpoints.Parse(group, YearOverYearGroup.All), search, page ?? 1,
                pageSize ?? InsightPaging.DefaultPageSize), cancellationToken))
            .ToHttpResult(http);
}
