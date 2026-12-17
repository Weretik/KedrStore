using Reports.Application.Features.CodeLinks.Commands.SetCodeHidden;

namespace Reports.Api.Endpoints.StockData.SetAdminStockCodeHidden;

internal static class SetAdminStockCodeHiddenEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("codes-without-product/{code}", Handle)
            .WithName("setAdminStockCodeHidden")
            .WithSummary("Mark or unmark a movement code «Не потрібен»")
            .WithDescription("A marked code leaves the list of codes without an Admin product. A repeat sets the same state. 404 when the code is not in the stored movement.")
            .Produces<CodeHiddenDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(string code, [FromBody] SetAdminStockCodeHiddenRequest request,
        ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new SetCodeHiddenCommand(code, request.Hidden ?? false), cancellationToken))
            .ToHttpResult(http);
}
