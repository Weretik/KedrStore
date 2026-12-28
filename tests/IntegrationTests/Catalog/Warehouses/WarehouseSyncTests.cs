using Catalog.Application.Features.OneCSync.Jobs.Warehouses;
using Catalog.Application.Features.OneCSync.Source.Warehouses;
using Catalog.Domain.Warehouses;
using Catalog.Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.Warehouses;

/// <summary>The two 1C warehouse jobs (spec catalog/017 WS-01…WS-05).</summary>
public sealed class WarehouseSyncTests
{
    [Fact]
    public async Task Warehouses_AddRenameAndDeactivate_AndKeepOurDescription()
    {
        await using var db = WarehouseTestData.CreateWithProducts();
        db.AddWarehouse("1", "Старий").Describe("Вхід з двору");
        db.AddWarehouse("2", "Закритий").Describe("Памʼятати");
        await db.SaveChangesAsync();

        var result = await SyncWarehouses(db, new("1", "Новий"), new("3", "Третій"), new("", "Без коду"), new("3", "Повтор"));

        Assert.Equal([("1", "Новий", "Вхід з двору", true), ("2", "Закритий", "Памʼятати", false), ("3", "Третій", null, true)],
            db.Warehouses.AsEnumerable().OrderBy(x => x.Id.Value).Select(x => (x.Id.Value, x.Name, x.Description, x.IsActive)));
        Assert.Equal((4, 1, 1, 1, 2), (result.Received, result.Created, result.Updated, result.Deleted, result.Skipped));
    }

    [Fact]
    public async Task AnEmptyAnswer_ChangesNothing()
    {
        await using var db = WarehouseTestData.CreateWithProducts();
        db.AddWarehouse("1", "Склад");
        db.AddStock(1, "1", 5);

        await SyncWarehouses(db);
        await SyncStocks(db);

        Assert.True(db.Warehouses.Single().IsActive);
        Assert.Null(db.Warehouses.Single().StocksSyncedAt);
        Assert.Equal([(1, "1", 5m)], db.Stocks());
    }

    [Fact]
    public async Task Stocks_ReplaceTheRoot_AndLeaveOtherRootsAndTheTotalAlone()
    {
        await using var db = WarehouseTestData.CreateWithProducts();
        db.AddWarehouse("1", "Перший");
        db.AddWarehouse("2", "Другий");
        db.AddStock(1, "1", 5);
        db.AddStock(1, "2", 7);
        db.AddStock(2, "1", 9);
        db.AddStock(3, "1", 11);

        var result = await SyncStocks(db,
            new(1, "1", 6), new(1, "2", 0), new(2, "2", 1), new(2, "2", 2.5m),
            new(2, "9", 4), new(999, "1", 4), new(2, "1", 0.001m));

        Assert.Equal([(1, "1", 6m), (2, "2", 2.5m), (3, "1", 11m)], db.Stocks());
        Assert.Equal((1, 1, 2), (result.Created, result.Updated, result.Deleted));
        Assert.All(db.Warehouses, warehouse => Assert.NotNull(warehouse.StocksSyncedAt));
        Assert.All(db.Products, product => Assert.Equal(0, product.Stock));
    }

    [Fact]
    public async Task ARepeatedStockSync_ChangesNothing()
    {
        await using var db = WarehouseTestData.CreateWithProducts();
        db.AddWarehouse("1", "Перший");
        OneCWarehouseStockDto[] sent = [new(1, "1", 6.129m)];
        await SyncStocks(db, sent);

        var repeated = await SyncStocks(db, sent);

        Assert.Equal((1, 0, 0), (repeated.Unchanged, repeated.Updated, repeated.Created));
        Assert.Equal([(1, "1", 6.13m)], db.Stocks());
    }

    private static Task<global::Catalog.Application.Features.OneCSync.Sync.ImportCounters> SyncWarehouses(
        CatalogDbContext db, params OneCWarehouseDto[] sent) =>
        new SyncOneCWarehousesJob(new FakeOneC { Warehouses = [.. sent] }, new TestRepository<Warehouse>(db),
            TimeProvider.System, NullLogger<SyncOneCWarehousesJob>.Instance).RunAsync(CancellationToken.None);

    private static Task<global::Catalog.Application.Features.OneCSync.Sync.ImportCounters> SyncStocks(
        CatalogDbContext db, params OneCWarehouseStockDto[] sent) =>
        new SyncOneCWarehouseStocksJob(new FakeOneC { WarehouseStocks = [.. sent] }, new TestRepository<Warehouse>(db),
            new TestRepository<WarehouseStock>(db), db,
            TimeProvider.System, NullLogger<SyncOneCWarehouseStocksJob>.Instance).RunAsync(Root, CancellationToken.None);
}
