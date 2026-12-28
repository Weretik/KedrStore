using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Sales.Api.Endpoints.Employees.GetAdminOneCEmployees;

namespace Sales.Api.Endpoints.Employees;

/// <summary>The admin «Співробітники 1С» (spec sales/012): read only, 1C owns the list.</summary>
public static class EmployeesEndpoints
{
    public static IEndpointRouteBuilder MapEmployeesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/one-c-employees")
            .WithTags("AdminOneCEmployees")
            .RequirePermission(PermissionCodes.Sections.SystemOneCEmployees);
        GetAdminOneCEmployeesEndpoint.Map(group);

        return endpoints;
    }
}
