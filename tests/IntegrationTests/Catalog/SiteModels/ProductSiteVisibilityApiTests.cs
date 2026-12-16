using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.Products.Shared;
using Catalog.Domain.Categories;
using Catalog.Domain.Products;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Catalog.SiteModels;

/// <summary>Spec catalog/014 over HTTP, on an in-memory Catalog store.</summary>
public sealed class ProductSiteVisibilityApiTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private const string Url = "/api/admin/products/731/site-visibility";

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Seo", HttpStatusCode.OK)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task SiteVisibility_IsForAdminAndSeo(string? role, HttpStatusCode expected)
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        using var put = await client.PutAsJsonAsync(Url, new { siteVisibility = "asOneC" });

        Assert.Equal(expected, put.StatusCode);
    }

    [Fact]
    public async Task Shown_WinsOver1C_AndAsOneCBringsItBack_SC01()
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using (var put = await admin.PutAsJsonAsync(Url, new { siteVisibility = "shown" }))
        {
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);
            using var body = JsonDocument.Parse(await put.Content.ReadAsStringAsync());
            Assert.True(body.RootElement.GetProperty("exportToSite").GetBoolean());
            Assert.False(body.RootElement.GetProperty("exportToSiteOneC").GetBoolean());
            Assert.Equal("shown", body.RootElement.GetProperty("siteVisibility").GetString());
        }

        using (var details = JsonDocument.Parse(await admin.GetStringAsync("/api/admin/products/by-slug/zamok-731")))
        {
            Assert.True(details.RootElement.GetProperty("exportToSite").GetBoolean());
            Assert.False(details.RootElement.GetProperty("exportToSiteOneC").GetBoolean());
            Assert.Equal("shown", details.RootElement.GetProperty("siteVisibility").GetString());
        }

        using var back = await admin.PutAsJsonAsync(Url, new { siteVisibility = "asOneC" });
        using var backBody = JsonDocument.Parse(await back.Content.ReadAsStringAsync());
        Assert.False(backBody.RootElement.GetProperty("exportToSite").GetBoolean());
    }

    [Fact]
    public async Task UnknownValue_Is400_AndUnknownProduct_Is404()
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using var wrong = await admin.PutAsJsonAsync(Url, new { siteVisibility = "maybe" });
        using var missing = await admin.PutAsJsonAsync("/api/admin/products/999/site-visibility",
            new { siteVisibility = "shown" });

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private static CatalogDbContext SeedCatalog()
    {
        var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(10), "000005513", "Замки", "zamky",
            CategoryPath.Create("n10")).Value);
        var product = Product.Create(ProductId.Create(731), "000005513", "Замок 731", "zamok-731",
            ProductCategoryId.Create(10), Now, 5, 1, false, false, exportToSite: false).Value;
        db.Products.Add(product);
        db.ProductListProjections.Add(ProductListProjection.Create(product.Id, product.Name, product.Name,
            product.ProductSlug, string.Empty, ProductCategoryId.Create(10), "zamky", inStock: true, isSale: false,
            isNew: false, exportToSite: false, retailPrice: 100));
        db.SaveChanges();
        return db;
    }

    private static WebApplicationFactory<Program> CreateFactory(CatalogDbContext catalog)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.AddTestRoleAuthentication();
                services.RemoveAll<IReadCatalogDbContext>();
                services.RemoveAll<CatalogDbContext>();
                services.AddSingleton(catalog);
                services.AddSingleton<IReadCatalogDbContext>(catalog);
                // The in-memory store has no SQL; the PostgreSQL rebuild is covered by its own tests.
                services.RemoveAll<IProductListProjectionRebuilder>();
                services.AddSingleton<IProductListProjectionRebuilder, NoopProjections>();
            });
        });

    private sealed class NoopProjections : IProductListProjectionRebuilder
    {
        public Task RebuildAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> RefreshPhotosAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
