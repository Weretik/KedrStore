using Reports.Application.Features.Comparison;
using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

namespace Reports.Api.Endpoints.Deviations.GetAdminSalesDeviations;

internal static class GetAdminSalesDeviationsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("deviations", Handle)
            .WithName("getAdminSalesDeviations").RequireRateLimiting("HeavyOperation")
            .WithSummary("Products or buyers that sag or sell over the norm in a month")
            .WithDescription("`month`: any day of a stored month. `threshold`: percent, 5–300 (default 30). `measure`: `quantity` (default) or `turnover` (dollars only). `subject`: `products` (default) or `buyers`. `base`: `usual` (default: the average of up to 12 other stored months, the nearest first) or `lastYear` (the same month a year earlier; 404 when it is not stored). «Usual» is scaled to the month's period; new and rare ones are listed apart.")
            .Produces<SalesDeviationsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // A missing month binds as default; the validator answers it with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? month = null, [FromQuery] int? threshold = null, [FromQuery] string? measure = null,
        [FromQuery] string? subject = null, [FromQuery] string? @base = null)
        => (await sender.Send(new GetSalesDeviationsQuery(month ?? default,
                threshold ?? GetSalesDeviationsValidator.DefaultThreshold,
                DeviationsEndpoints.Parse(measure, DeviationMeasure.Quantity), DeviationsEndpoints.Parse(subject, DeviationSubject.Products),
                DeviationsEndpoints.Parse(@base, ComparisonBase.Usual)), cancellationToken))
            .ToHttpResult(http);
}
