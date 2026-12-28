using BuildingBlocks.Application.Outbox;

namespace Scheduling.Application.Features.Catalog;

/// <summary>Stable task keys: rows in the database and the names the job runs (--tasks).</summary>
public static class ScheduledTaskKeys
{
    public const string Outbox = "outbox";
    public const string OneCOrders = OutboxLanes.OneCOrders;
    public const string Stocks = "stocks";
    public const string WarehouseStocks = "warehouse-stocks";
    public const string Warehouses = "warehouses";
    public const string Prices = "prices";
    public const string Catalog = "catalog";
    public const string Customers = "customers";
    public const string Employees = "one-c-employees";
    public const string Media = "media";
    public const string FullSync = "full-sync";
    public const string ProductList = "product-list";

    /// <summary>Reports (reports/001 R-13); the Reports module names the same key.</summary>
    public const string SalesUploads = "reports-sales-uploads";
}
