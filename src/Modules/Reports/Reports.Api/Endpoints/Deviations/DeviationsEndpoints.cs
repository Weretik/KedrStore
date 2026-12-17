using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Deviations.GetAdminSalesDeviationItem;
using Reports.Api.Endpoints.Deviations.GetAdminSalesDeviations;

namespace Reports.Api.Endpoints.Deviations;

/// <summary>Spec reports/001 R-6, R-15, R-16: products or buyers that sell noticeably below or above usual, and one of them. Permission `reports.sales`.</summary>
public static class DeviationsEndpoints
{
    public static IEndpointRouteBuilder MapDeviationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminSalesDeviationsEndpoint.Map(group);
        GetAdminSalesDeviationItemEndpoint.Map(group);
        return endpoints;
    }
}
