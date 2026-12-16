using Content.Application.Features.Home.Commands.UpdateHomeFaqItem;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Content.Api.Endpoints.Home.Shared;

namespace Content.Api.Endpoints.Home.UpdateAdminHomeFaqItem;

internal static class UpdateAdminHomeFaqItemEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("faq/{id:long}", Handle)
            .WithName("updateAdminHomeFaqItem")
            .WithSummary("Replace the texts of a question")
            .WithDescription("Access by the section permission (spec identity/003).")
            .Produces<AdminHomeBlocksResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        [FromRoute] long id, [FromBody] HomeFaqItemRequest request, ISender sender, HttpContext http,
        CancellationToken cancellationToken)
        => (await sender.Send(new UpdateHomeFaqItemCommand(id, HomeResponseMapper.ToInput(request)),
            cancellationToken)).Map(HomeResponseMapper.ToResponse).ToHttpResult(http);
}
