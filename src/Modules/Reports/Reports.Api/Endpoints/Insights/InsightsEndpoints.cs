using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Insights.GetAdminBuyerFlow;
using Reports.Api.Endpoints.Insights.GetAdminYearOverYear;

namespace Reports.Api.Endpoints.Insights;

/// <summary>Spec reports/002: sales insights over a period of up to two years. Permission `reports.sales`.</summary>
public static class InsightsEndpoints
{
    public static IEndpointRouteBuilder MapInsightsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminYearOverYearEndpoint.Map(group);
        GetAdminBuyerFlowEndpoint.Map(group);
        return endpoints;
    }
}
