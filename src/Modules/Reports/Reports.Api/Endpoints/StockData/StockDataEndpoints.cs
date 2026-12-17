using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.StockData.GetAdminStockCodeLinks;
using Reports.Api.Endpoints.StockData.GetAdminStockCodesWithoutProduct;
using Reports.Api.Endpoints.StockData.GetAdminStockMonths;
using Reports.Api.Endpoints.StockData.GetAdminStockUpload;
using Reports.Api.Endpoints.StockData.GetAdminStockUploads;
using Reports.Api.Endpoints.StockData.SetAdminStockCodeHidden;
using Reports.Api.Endpoints.StockData.SetAdminStockCodeLink;
using Reports.Api.Endpoints.StockData.UploadAdminStockFile;

namespace Reports.Api.Endpoints.StockData;

/// <summary>
/// Spec reports/003 S-1…S-10: the 1C movement file «Рух товарів» queued for processing, the stored months, and matching
/// sales names with 1C codes. Permission `reports.sales`.
/// </summary>
public static class StockDataEndpoints
{
    public static IEndpointRouteBuilder MapStockDataEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/stock")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        UploadAdminStockFileEndpoint.Map(group);
        GetAdminStockUploadsEndpoint.Map(group);
        GetAdminStockUploadEndpoint.Map(group);
        GetAdminStockMonthsEndpoint.Map(group);
        GetAdminStockCodeLinksEndpoint.Map(group);
        SetAdminStockCodeLinkEndpoint.Map(group);
        GetAdminStockCodesWithoutProductEndpoint.Map(group);
        SetAdminStockCodeHiddenEndpoint.Map(group);
        return endpoints;
    }
}
