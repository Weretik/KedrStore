using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Pricing;
using Catalog.Contracts.Warehouses;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Catalog.Warehouses;

/// <summary>Spec catalog/017 over HTTP on an in-memory catalog: warehouses, stock by warehouse and every price.</summary>
public sealed class WarehousesApiTests
{
    private const string Warehouses = "/api/admin/warehouses";
    private const string Stocks = "/api/admin/warehouse-stocks";

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.OK)]
    public async Task OnlyStaff_SeesWarehousesStocksAndPrices(string? role, HttpStatusCode expected)
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        foreach (var route in new[] { Warehouses, $"{Stocks}?productIds=1", "/api/admin/products/1/prices" })
            Assert.Equal(expected, (await client.GetAsync(route)).StatusCode);
    }

    [Fact]
    public async Task List_HasActiveWarehouses_WithDescriptionAndProductCount()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        Assert.Equal(HttpStatusCode.NoContent,
            (await manager.PutAsJsonAsync($"{Warehouses}/2/description", new { description = " Вхід з двору " })).StatusCode);
        var list = await manager.GetFromJsonAsync<AdminWarehouseListDto>(Warehouses);

        Assert.Equal(WarehouseTestData.Yesterday, list!.SyncedAt);
        Assert.Equal([new AdminWarehouseDto("1", "А-склад", null, 1), new AdminWarehouseDto("2", "Б-склад", "Вхід з двору", 2)],
            list.Items);
    }

    [Fact]
    public async Task Description_IsRefused_ForAGoneWarehouseOrALongText()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        Assert.Equal(HttpStatusCode.NotFound,
            (await manager.PutAsJsonAsync($"{Warehouses}/3/description", new { description = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await manager.PutAsJsonAsync($"{Warehouses}/1/description", new { description = new string('x', 501) })).StatusCode);
    }

    [Fact]
    public async Task Stocks_ListOnlyWarehousesThatHoldTheProduct_LargestFirst()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        var stocks = await manager.GetFromJsonAsync<ProductWarehouseStocksDto>($"{Stocks}?productIds=1&productIds=3&productIds=1");

        Assert.Equal([1, 3], stocks!.Items.Select(item => item.ProductId));
        Assert.Equal([new WarehouseQuantityDto("2", "Б-склад", 8), new WarehouseQuantityDto("1", "А-склад", 5)],
            stocks.Items[0].Warehouses);
        Assert.Empty(stocks.Items[1].Warehouses);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.GetAsync(Stocks)).StatusCode);
    }

    [Fact]
    public async Task Prices_KeepTheirCurrency_AndThePurchasePriceNeedsItsRight()
    {
        await using var db = Seed();
        db.AddPrice(11, "Розница халтмаг 30%", 341, CurrencyCode.Uah);
        db.AddPrice(1, "*ОПТ $", 5.5m, CurrencyCode.Usd);
        db.AddPrice(7, "****5 ЗАКУП", 3.1m, CurrencyCode.Usd);
        using var factory = CreateFactory(db);
        using var admin = factory.CreateClientWithRole("Admin");
        const string route = "/api/admin/products/1/prices";

        var all = await admin.GetFromJsonAsync<AdminProductPriceDto[]>(route);

        Assert.Equal([new(1, "*ОПТ $", 5.5m, "USD", false), new(7, "****5 ЗАКУП", 3.1m, "USD", false),
            new AdminProductPriceDto(11, "Розница халтмаг 30%", 341, "UAH", true)], all!);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/products/999/prices")).StatusCode);
    }

    private static CatalogDbContext Seed()
    {
        var db = WarehouseTestData.CreateWithProducts();
        db.AddWarehouse("2", "Б-склад");
        db.AddWarehouse("1", "А-склад");
        db.AddWarehouse("3", "Закритий").Deactivate();
        db.AddStock(1, "1", 5);
        db.AddStock(1, "2", 8);
        db.AddStock(1, "3", 99);
        db.AddStock(2, "2", 1);
        return db;
    }

    private static WebApplicationFactory<Program> CreateFactory(CatalogDbContext db)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.AddTestRoleAuthentication();
                services.RemoveAll<IReadCatalogDbContext>();
                services.RemoveAll<CatalogDbContext>();
                services.AddSingleton(db);
                services.AddSingleton<IReadCatalogDbContext>(db);
            });
        });
}
