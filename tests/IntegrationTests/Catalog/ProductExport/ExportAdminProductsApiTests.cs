using System.Net;
using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.Products.Shared;
using Catalog.Domain.Categories;
using Catalog.Domain.Products;
using Catalog.Infrastructure.Persistence;
using ClosedXML.Excel;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Catalog.ProductExport;

/// <summary>Spec catalog/015 over HTTP, on an in-memory Catalog store.</summary>
public sealed class ExportAdminProductsApiTests
{
    private const string Url = "/api/admin/products/export";
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task Export_IsForStaffWithTheProductsSection_SC06(string? role, HttpStatusCode expected)
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        using var response = await client.GetAsync(Url);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task WithoutCategories_GivesEveryProductById_SC01()
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using var response = await admin.GetAsync(Url);

        Assert.Equal(Xlsx, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("1, 2, 3", await IdsAsync(response));
    }

    [Fact]
    public async Task ACategoryAndItsSubcategory_GiveTheBranchOnce_SC02()
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using var branch = await admin.GetAsync($"{Url}?categoryIds=10&categoryIds=11");
        using var leaf = await admin.GetAsync($"{Url}?categoryIds=11&categoryIds=20");

        Assert.Equal("1, 3", await IdsAsync(branch));
        Assert.Equal("2, 3", await IdsAsync(leaf));
    }

    [Fact]
    public async Task OnTheSite_IsTheManualChoice_NotThe1CValue_SC03()
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using var response = await admin.GetAsync($"{Url}?categoryIds=20");

        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.Equal("Так", workbook.Worksheet(1).Cell("C2").GetString());
    }

    [Theory]
    [InlineData("categoryIds=999")]
    [InlineData("categoryIds=10&categoryIds=999")]
    [InlineData("categoryIds=0")]
    public async Task AnUnknownOrWrongCategory_Is400_SC04(string query)
    {
        await using var catalog = SeedCatalog();
        using var factory = CreateFactory(catalog);
        using var admin = factory.CreateClientWithRole("Admin");

        using var response = await admin.GetAsync($"{Url}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<string> IdsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        return string.Join(", ", workbook.Worksheet(1).RowsUsed().Skip(1).Select(row => row.Cell(1).GetString()));
    }

    /// <summary>Category 10 with subcategory 11, and category 20; product 2 is shown on the site by hand, 1C says no.</summary>
    private static CatalogDbContext SeedCatalog()
    {
        var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        AddCategory(db, 10, "n10", null);
        AddCategory(db, 11, "n10.n11", 10);
        AddCategory(db, 20, "n20", null);
        AddProduct(db, 3, 11, ProductSiteVisibility.AsOneC);
        AddProduct(db, 1, 10, ProductSiteVisibility.AsOneC);
        AddProduct(db, 2, 20, ProductSiteVisibility.Shown);
        db.SaveChanges();
        return db;
    }

    private static void AddCategory(CatalogDbContext db, int id, string path, int? parentId)
        => db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(id), "000005513", $"Категорія {id}",
            $"category-{id}", CategoryPath.Create(path),
            parentId is { } parent ? ProductCategoryId.Create(parent) : null).Value);

    private static void AddProduct(CatalogDbContext db, int id, int categoryId, ProductSiteVisibility visibility)
    {
        var product = Product.Create(ProductId.Create(id), "000005513", $"Замок {id}", $"zamok-{id}",
            ProductCategoryId.Create(categoryId), Now, 5, 1, false, false, exportToSite: false).Value;
        product.SetSiteVisibility(visibility, Now);
        db.Products.Add(product);
        db.ProductListProjections.Add(ProductListProjection.Create(product.Id, product.Name, product.Name,
            product.ProductSlug, string.Empty, product.CategoryId, $"category-{categoryId}", inStock: true,
            isSale: false, isNew: false, exportToSite: product.ExportToSite, retailPrice: 100));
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
            });
        });
}
