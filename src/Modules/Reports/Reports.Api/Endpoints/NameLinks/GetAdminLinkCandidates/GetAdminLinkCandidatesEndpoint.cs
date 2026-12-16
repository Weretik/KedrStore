using Reports.Api.Endpoints.NameLinks.Shared;
using Reports.Application.Features.NameLinks.Queries.GetLinkCandidates;

namespace Reports.Api.Endpoints.NameLinks.GetAdminLinkCandidates;

internal static class GetAdminLinkCandidatesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("candidates", Handle)
            .WithName("getAdminLinkCandidates")
            .WithSummary("Admin products or clients a report name can be linked with")
            .WithDescription("`kind`: `product` or `buyer`; `search`: words of the name or the 1C code.")
            .Produces<IReadOnlyList<LinkCandidateDto>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? kind = null, [FromQuery] string? search = null, [FromQuery] int? limit = null)
        => (await sender.Send(new GetLinkCandidatesQuery(NameLinkKindParameter.Parse(kind), search ?? string.Empty,
                limit ?? 20), cancellationToken))
            .ToHttpResult(http);
}
