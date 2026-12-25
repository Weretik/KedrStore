using Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;
using Catalog.Contracts.SiteModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.SiteModelDocuments.SetAdminSiteModelDocuments;

internal static class SetAdminSiteModelDocumentsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/documents", Handle)
            .WithName("setAdminSiteModelDocuments")
            .WithSummary("Save the model's documents")
            .WithDescription("Replaces the whole list in the sent order: titles, added, replaced and removed files. The file of a removed or replaced document is deleted. Only an accepted model has documents (409 for a proposed one); up to 10.")
            .Produces<SiteModelDocumentsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> Handle(
        [FromRoute] int id, [FromBody] SetSiteModelDocumentsRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new SetSiteModelDocumentsCommand(id, request), cancellationToken)).ToHttpResult(http);
}
