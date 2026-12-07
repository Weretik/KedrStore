using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.PriceTypes;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Catalog.PriceTypes;

/// <summary>
/// Spec sales/010 SC-01, SC-02 over HTTP on an in-memory catalog: the list, who may use it, and the refusals of the
/// currency change. The change itself (a transaction with a set-based update) is covered on PostgreSQL.
/// </summary>
public sealed class PriceTypesApiTests
{
    private const string Route = "/api/admin/price-types";

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.OK)]
    public async Task PriceTypes_AreForStaffWhoManageProducts(string? role, HttpStatusCode expected)
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        Assert.Equal(expected, (await client.GetAsync(Route)).StatusCode);
        using var put = await client.PutAsJsonAsync($"{Route}/11/currency", new { currency = "UAH" });
        Assert.Equal(expected, put.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsEveryTypeWithItsCurrency_ByCode()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        using var body = JsonDocument.Parse(await manager.GetStringAsync(Route));

        Assert.Equal([(1, "*ОПТ $", "USD"), (2, "*ОПТ ГРН", "UAH"), (11, "Розница халтмаг 30%", "UAH")],
            body.RootElement.EnumerateArray().Select(type => (type.GetProperty("id").GetInt32(),
                type.GetProperty("name").GetString(), type.GetProperty("currency").GetString())));
    }

    [Fact]
    public async Task TheSiteRetailType_CannotBecomeDollars()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        using var response = await manager.PutAsJsonAsync($"{Route}/11/currency", new { currency = "USD" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("UAH", await response.Content.ReadAsStringAsync());
        Assert.Equal(CurrencyCode.Uah, db.PriceTypes.Single(type => type.Id == PriceTypeId.Create(11)).Currency);
    }

    [Theory]
    [InlineData(99, "USD", HttpStatusCode.NotFound)]
    [InlineData(2, "EUR", HttpStatusCode.BadRequest)]
    [InlineData(2, "", HttpStatusCode.BadRequest)]
    public async Task AnUnknownTypeOrCurrency_IsRefused(int priceTypeId, string currency, HttpStatusCode expected)
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        using var response = await manager.PutAsJsonAsync($"{Route}/{priceTypeId}/currency", new { currency });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task TheSameCurrencyAgain_ChangesNothing()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var manager = factory.CreateClientWithRole("Manager");

        using var response = await manager.PutAsJsonAsync($"{Route}/1/currency", new { currency = "usd" });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("USD", body.RootElement.GetProperty("currency").GetString());
    }

    private static CatalogDbContext Seed()
    {
        var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(11), "Розница халтмаг 30%"));
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(2), "*ОПТ ГРН"));
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(1), "*ОПТ $"));
        db.SaveChanges();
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
