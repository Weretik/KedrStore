using Reports.Api.Endpoints.NameLinks.Shared;
using Reports.Application.Features.NameLinks.Queries.GetNameLinks;

namespace Reports.Api.Endpoints.NameLinks.GetAdminNameLinks;

internal static class GetAdminNameLinksEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminNameLinks")
            .WithSummary("Product or buyer names of the reports with their links")
            .WithDescription("`kind`: `product` or `buyer`. `onlyUnlinked` (default true) lists names without a link. Names used in more lines first; `pageSize` up to 100.")
            .Produces<NameLinksPageDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken,
        [FromQuery] string? kind = null, [FromQuery] bool? onlyUnlinked = null, [FromQuery] string? search = null,
        [FromQuery] int? page = null, [FromQuery] int? pageSize = null)
        => (await sender.Send(new GetNameLinksQuery(NameLinkKindParameter.Parse(kind), onlyUnlinked ?? true, search,
                page ?? 1, pageSize ?? 50), cancellationToken))
            .ToHttpResult(http);
}
