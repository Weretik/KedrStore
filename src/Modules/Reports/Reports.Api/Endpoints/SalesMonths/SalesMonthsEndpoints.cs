using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesBuyers;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesByMonth;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesMonths;

namespace Reports.Api.Endpoints.SalesMonths;

/// <summary>Spec reports/001: stored months of the 1C sales report and sales by month. Permission `reports.sales` (spec identity/003).</summary>
public static class SalesMonthsEndpoints
{
    public static IEndpointRouteBuilder MapSalesMonthsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminSalesMonthsEndpoint.Map(group);
        GetAdminSalesByMonthEndpoint.Map(group);
        GetAdminSalesBuyersEndpoint.Map(group);
        return endpoints;
    }
}
