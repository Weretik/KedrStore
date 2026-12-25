using Catalog.Application.Features.SiteModelDocuments.Queries.GetSiteModelDocuments;
using Catalog.Contracts.SiteModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.SiteModelDocuments.GetAdminSiteModelDocuments;

internal static class GetAdminSiteModelDocumentsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}/documents", Handle)
            .WithName("getAdminSiteModelDocuments")
            .WithSummary("Get the model's documents in site order")
            .Produces<SiteModelDocumentsDto>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] int id, ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetSiteModelDocumentsQuery(id), cancellationToken)).ToHttpResult(http);
}
