using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.StockAnalysis.GetAdminSlowStock;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockAbc;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockDiscrepancies;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockForecast;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockGroups;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockProduct;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockPurchases;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockSummary;
using Reports.Api.Endpoints.StockAnalysis.GetAdminStockTurnover;

namespace Reports.Api.Endpoints.StockAnalysis;

/// <summary>
/// Spec reports/003 S-11…S-22: stock and purchase analysis at the end of a whole stored movement month, money in
/// dollars at the sales price. Permission `reports.sales`.
/// </summary>
public static class StockAnalysisEndpoints
{
    public static IEndpointRouteBuilder MapStockAnalysisEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/stock")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminStockSummaryEndpoint.Map(group);
        GetAdminSlowStockEndpoint.Map(group);
        GetAdminStockPurchasesEndpoint.Map(group);
        GetAdminStockForecastEndpoint.Map(group);
        GetAdminStockTurnoverEndpoint.Map(group);
        GetAdminStockDiscrepanciesEndpoint.Map(group);
        GetAdminStockAbcEndpoint.Map(group);
        GetAdminStockProductEndpoint.Map(group);
        GetAdminStockGroupsEndpoint.Map(group);
        return endpoints;
    }
}
