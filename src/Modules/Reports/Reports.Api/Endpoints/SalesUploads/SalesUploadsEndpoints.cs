using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.SalesUploads.GetAdminSalesUpload;
using Reports.Api.Endpoints.SalesUploads.GetAdminSalesUploads;
using Reports.Api.Endpoints.SalesUploads.GetSalesUploadByKey;
using Reports.Api.Endpoints.SalesUploads.UploadAdminSalesFile;
using Reports.Api.Endpoints.SalesUploads.UploadSalesFileByKey;

namespace Reports.Api.Endpoints.SalesUploads;

/// <summary>
/// Spec reports/001 R-13: sales report files queued for the background processing and their status. The admin
/// endpoints need the permission `reports.sales` (spec identity/003); the script's two sign in with the upload key (R-12).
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
        UploadSalesFileByKeyEndpoint.Map(endpoints);
        GetSalesUploadByKeyEndpoint.Map(endpoints);
        return endpoints;
    }
}
