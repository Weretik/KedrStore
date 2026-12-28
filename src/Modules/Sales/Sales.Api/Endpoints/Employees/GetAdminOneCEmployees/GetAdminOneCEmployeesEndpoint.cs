using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Sales.Application.Features.Employees.Queries.GetOneCEmployees;

namespace Sales.Api.Endpoints.Employees.GetAdminOneCEmployees;

internal static class GetAdminOneCEmployeesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName("getAdminOneCEmployees")
            .WithSummary("List the 1C employees")
            .WithDescription("Spec sales/012. The employees 1C last sent, by name; some dozens of rows, no paging. They are not admin users.")
            .Produces<OneCEmployeeListDto>()
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(ISender sender, HttpContext http, CancellationToken cancellationToken)
        => (await sender.Send(new GetOneCEmployeesQuery(), cancellationToken)).ToHttpResult(http);
}
