using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.SalesUploads.GetAdminSalesUpload;
using Reports.Api.Endpoints.SalesUploads.GetAdminSalesUploads;
using Reports.Api.Endpoints.SalesUploads.UploadAdminSalesFile;

namespace Reports.Api.Endpoints.SalesUploads;

/// <summary>
/// Spec reports/001 R-13: sales report files queued for the background processing and their status. The
/// endpoints need the permission `reports.sales` (spec identity/003).
/// </summary>
public static class SalesUploadsEndpoints
{
    public static IEndpointRouteBuilder MapSalesUploadsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        UploadAdminSalesFileEndpoint.Map(group);
        GetAdminSalesUploadsEndpoint.Map(group);
        GetAdminSalesUploadEndpoint.Map(group);
        return endpoints;
    }
}
