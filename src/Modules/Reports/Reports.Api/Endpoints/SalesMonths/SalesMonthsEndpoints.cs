using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesBuyers;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesByMonth;
using Reports.Api.Endpoints.SalesMonths.GetAdminSalesMonths;
using Reports.Api.Endpoints.SalesMonths.UploadAdminSalesMonth;

namespace Reports.Api.Endpoints.SalesMonths;

/// <summary>Spec reports/001: uploaded months of the 1C sales report and sales by month. Administrator only (R-9).</summary>
public static class SalesMonthsEndpoints
{
    public static IEndpointRouteBuilder MapSalesMonthsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequireAuthorization(PolicyNames.RequireAdminRole);
        UploadAdminSalesMonthEndpoint.Map(group);
        GetAdminSalesMonthsEndpoint.Map(group);
        GetAdminSalesByMonthEndpoint.Map(group);
        GetAdminSalesBuyersEndpoint.Map(group);
        return endpoints;
    }
}
