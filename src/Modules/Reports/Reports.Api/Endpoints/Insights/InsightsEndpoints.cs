using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.Insights.GetAdminBuyerFlow;
using Reports.Api.Endpoints.Insights.GetAdminBuyerSuggestions;
using Reports.Api.Endpoints.Insights.GetAdminSalesAbc;
using Reports.Api.Endpoints.Insights.GetAdminSeasonality;
using Reports.Api.Endpoints.Insights.GetAdminYearOverYear;

namespace Reports.Api.Endpoints.Insights;

/// <summary>
/// Spec reports/002: sales insights over the stored months in dollars (R-17 year over year, R-18 new and lost buyers,
/// R-19 ABC, R-20 seasonality, R-21 what to offer a buyer). Permission `reports.sales`.
/// </summary>
public static class InsightsEndpoints
{
    public static IEndpointRouteBuilder MapInsightsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminYearOverYearEndpoint.Map(group);
        GetAdminBuyerFlowEndpoint.Map(group);
        GetAdminSalesAbcEndpoint.Map(group);
        GetAdminSeasonalityEndpoint.Map(group);
        GetAdminBuyerSuggestionsEndpoint.Map(group);
        return endpoints;
    }
}
