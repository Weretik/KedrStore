using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Insights.GetAdminBuyerSuggestions;
using Reports.Api.Endpoints.Insights.GetAdminSalesAbc;
using Reports.Api.Endpoints.Insights.GetAdminSeasonality;

namespace Reports.Api.Endpoints.Insights;

/// <summary>
/// Spec reports/002: sales insights over the stored months in dollars (R-19 ABC, R-20 seasonality, R-21 what to offer a
/// buyer). Permission `reports.sales`.
/// </summary>
public static class InsightsEndpoints
{
    public static IEndpointRouteBuilder MapInsightsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminSalesAbcEndpoint.Map(group);
        GetAdminSeasonalityEndpoint.Map(group);
        GetAdminBuyerSuggestionsEndpoint.Map(group);
        return endpoints;
    }
}
