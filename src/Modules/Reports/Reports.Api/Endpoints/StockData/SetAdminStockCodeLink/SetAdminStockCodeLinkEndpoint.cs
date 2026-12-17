using Reports.Application.Features.CodeLinks.Commands.SetCodeLink;

namespace Reports.Api.Endpoints.StockData.SetAdminStockCodeLink;

internal static class SetAdminStockCodeLinkEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("code-links", Handle)
            .WithName("setAdminStockCodeLink")
            .WithSummary("Link a sales product name with a 1C code, mark it «Не товар» or remove the link")
            .WithDescription("A `code` links the name and wins over the product link and the same movement name; `notProduct: true` marks «Не товар»; neither removes the manual link. A repeat sets the same state. 404 when the name is not in the stored sales or the code is not in the stored movement.")
            .Produces<CodeLinkStateDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle([FromBody] SetAdminStockCodeLinkRequest request, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new SetCodeLinkCommand(request.Name ?? string.Empty, request.Code,
            request.NotProduct ?? false), cancellationToken)).ToHttpResult(http);
}
