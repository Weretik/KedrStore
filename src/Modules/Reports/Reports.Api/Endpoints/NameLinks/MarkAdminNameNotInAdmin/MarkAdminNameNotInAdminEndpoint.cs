using Reports.Application.Features.NameLinks.Commands.MarkNameNotInAdmin;

namespace Reports.Api.Endpoints.NameLinks.MarkAdminNameNotInAdmin;

internal static class MarkAdminNameNotInAdminEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("not-in-admin", Handle)
            .WithName("markAdminNameNotInAdmin")
            .WithSummary("Mark a report buyer as missing from the Admin")
            .WithDescription("For a buyer that 1C does not send to the site yet: the buyer is no longer counted as unlinked, and an earlier link is dropped. A later upload links the buyer automatically once a client with the same name appears. A repeat changes nothing. 404 when the buyer is not in the reports.")
            .Produces<MarkNameNotInAdminResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle([FromBody] MarkAdminNameNotInAdminRequest request, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new MarkNameNotInAdminCommand(request.Name ?? string.Empty), cancellationToken))
            .ToHttpResult(http);
}
