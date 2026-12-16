using Reports.Api.Endpoints.NameLinks.Shared;
using Reports.Application.Features.NameLinks.Commands.LinkName;

namespace Reports.Api.Endpoints.NameLinks.LinkAdminName;

internal static class LinkAdminNameEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("", Handle)
            .WithName("linkAdminName")
            .WithSummary("Link a report name with an Admin product or client")
            .WithDescription("Kept for every month and wins over the automatic link; the same call changes a link. 404 when the name is not in the reports or no record has the code.")
            .Produces<LinkNameResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle([FromBody] LinkAdminNameRequest request, ISender sender,
        HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new LinkNameCommand(NameLinkKindParameter.Parse(request.Kind),
                request.Name ?? string.Empty, request.TargetCode ?? string.Empty), cancellationToken))
            .ToHttpResult(http);
}
