using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesBuyers;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesByMonth;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesMonths;
using Reports.Api.Endpoints.SalesMonths.UploadAdminSalesMonth;
using Reports.Api.Endpoints.SalesMonths.UploadSalesMonthsByKey;

namespace Reports.Api.Endpoints.SalesMonths;

/// <summary>Spec reports/001: uploaded months of the 1C sales report and sales by month. Administrator only (R-9).</summary>
public static class SalesMonthsEndpoints
{
    public static IEndpointRouteBuilder MapSalesMonthsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        UploadAdminSalesMonthEndpoint.Map(group);
        GetAdminSalesMonthsEndpoint.Map(group);
        GetAdminSalesByMonthEndpoint.Map(group);
        GetAdminSalesBuyersEndpoint.Map(group);
        // R-12: the script's upload signs in with the upload key, not a session.
        UploadSalesMonthsByKeyEndpoint.Map(endpoints);
        return endpoints;
    }
}
