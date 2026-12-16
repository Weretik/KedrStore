using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

namespace Reports.Api.Endpoints.Deviations.GetAdminSalesDeviations;

internal static class GetAdminSalesDeviationsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("deviations", Handle)
            .WithName("getAdminSalesDeviations").RequireRateLimiting("HeavyOperation")
            .WithSummary("Products that sag or sell over the norm in a month")
            .WithDescription("`month`: any day of a stored month. `threshold`: percent, 5–300 (default 30). `measure`: `quantity` (default) or `turnover`. «Usual» is the average of up to 12 stored months before it, scaled to the month's period; new and rare products are listed apart.")
            .Produces<SalesDeviationsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    // A missing month binds as default and an unknown measure as 0; the validator answers both with 400.
    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? month = null, [FromQuery] int? threshold = null, [FromQuery] string? measure = null)
        => (await sender.Send(new GetSalesDeviationsQuery(month ?? default,
                threshold ?? GetSalesDeviationsValidator.DefaultThreshold, Measure(measure)), cancellationToken))
            .ToHttpResult(http);

    private static DeviationMeasure Measure(string? text) =>
        string.IsNullOrWhiteSpace(text) ? DeviationMeasure.Quantity
        : Enum.TryParse<DeviationMeasure>(text, ignoreCase: true, out var measure) && Enum.IsDefined(measure)
            ? measure
            : default;
}
