using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Deviations.GetAdminSalesDeviations;

namespace Reports.Api.Endpoints.Deviations;

/// <summary>Spec reports/001 R-6: products that sell noticeably below or above usual. Administrator only (R-9).</summary>
public static class DeviationsEndpoints
{
    public static IEndpointRouteBuilder MapDeviationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        GetAdminSalesDeviationsEndpoint.Map(endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales));
        return endpoints;
    }
}
