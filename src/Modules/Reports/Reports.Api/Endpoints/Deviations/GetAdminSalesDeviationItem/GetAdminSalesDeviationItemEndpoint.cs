using Reports.Application.Features.Comparison;
using Reports.Application.Features.Deviations.Queries.GetSalesDeviationItem;

namespace Reports.Api.Endpoints.Deviations.GetAdminSalesDeviationItem;

internal static class GetAdminSalesDeviationItemEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("deviations/item", Handle)
            .WithName("getAdminSalesDeviationItem").RequireRateLimiting("HeavyOperation")
            .WithSummary("One product or buyer of the deviation report by month")
            .WithDescription("`key`: the name key of a row of `getAdminSalesDeviations`; `month`, `subject`, `measure` and `base` as there. Its amount in every stored month, «зазвичай» for a whole month, and the buyers of a product (or the products of a buyer) that made the difference this month, the biggest first.")
            .Produces<SalesDeviationItemDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] DateOnly? month = null, [FromQuery] string? key = null, [FromQuery] string? subject = null,
        [FromQuery] string? measure = null, [FromQuery] string? @base = null)
        => (await sender.Send(new GetSalesDeviationItemQuery(month ?? default, key ?? string.Empty,
                DeviationsEndpoints.Parse(subject, DeviationSubject.Products),
                DeviationsEndpoints.Parse(measure, DeviationMeasure.Quantity),
                DeviationsEndpoints.Parse(@base, ComparisonBase.Usual)), cancellationToken))
            .ToHttpResult(http);
}
