using Reports.Application.Features.StockUploads.Queries.GetStockMonths;

namespace Reports.Api.Endpoints.StockData.GetAdminStockMonths;

internal static class GetAdminStockMonthsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("months", Handle)
            .WithName("getAdminStockMonths").RequireRateLimiting("HeavyOperation")
            .WithSummary("The stored movement months with their checks")
            .WithDescription("Newest first: period, `isPartial` (a running month), rows, codes, `newCodes` (absent from every earlier month), negative rows with up to 20 examples, skipped rows, totals of in, out and end, `discrepancies` (codes whose «Расход» differs from the sold quantity by at least 1), `startMismatches` (codes whose start differs from the end of the month before; null when that month is not stored), the source file and when it was stored.")
            .Produces<IReadOnlyList<StockMonthDto>>();

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetStockMonthsQuery(), cancellationToken)).ToHttpResult(http);
}
