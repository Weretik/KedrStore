using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Overview.GetAdminSalesOverview;

namespace Reports.Api.Endpoints.Overview;

/// <summary>Spec reports/001 R-14: the «Огляд» of a month. Permission `reports.sales` (spec identity/003).</summary>
public static class OverviewEndpoints
{
    public static IEndpointRouteBuilder MapOverviewEndpoints(this IEndpointRouteBuilder endpoints)
    {
        GetAdminSalesOverviewEndpoint.Map(endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales));
        return endpoints;
    }
}
