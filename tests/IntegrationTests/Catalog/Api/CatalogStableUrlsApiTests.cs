using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.Products.Shared;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Categories;
using Catalog.Domain.Categories.Content;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Slugs;
using Catalog.Domain.Attributes;
using Catalog.Domain.Categories;
using Catalog.Domain.Groups;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Slugs;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Catalog.Api;

/// <summary>SC-006, SC-007, SC-008, SC-010, SC-012 and the Admin-only rules over HTTP, on an in-memory catalog.</summary>
public sealed class CatalogStableUrlsApiTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("PUT", "/api/categories/2/content/uk")]
    [InlineData("PUT", "/api/categories/2/slug")]
    [InlineData("PUT", "/api/categories/2/site-visibility")]
    [InlineData("PUT", "/api/admin/products/20/slug")]
    [InlineData("GET", "/api/categories?deleted=true")]
    [InlineData("GET", "/api/admin/products?deleted=true")]
    public async Task Manager_IsForbiddenFromAdminOnlyOperations(string method, string url)
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClientWithRole("Manager");

        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "PUT")
            request.Content = JsonContent.Create(new { slug = "nova-adresa" });
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>Spec identity/004: addresses, category texts and search settings belong to the SEO administrator.</summary>
    [Theory]
    [InlineData("/api/categories/2/content/uk")]
    [InlineData("/api/categories/2/slug")]
    [InlineData("/api/categories/2/search-settings")]
    [InlineData("/api/admin/products/20/slug")]
    [InlineData("/api/admin/product-groups/1/slug")]
    public async Task Admin_IsForbiddenFromSeoChanges(string url)
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClientWithRole("Admin");

        using var response = await client.PutAsJsonAsync(url, new { slug = "nova-adresa" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_HidesCategory_ThenItsPublicPageIsNotFound_SC_M14()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var admin = factory.CreateClientWithRole("SeoAdmin");

        using var hide = await admin.PutAsJsonAsync("/api/categories/2/site-visibility", new { isShownOnSite = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        using var list = JsonDocument.Parse(await (await admin.GetAsync("/api/categories")).Content.ReadAsStringAsync());
        Assert.Contains(list.RootElement.EnumerateArray(), row =>
            row.GetProperty("id").GetInt32() == 2 && !row.GetProperty("isShownOnSite").GetBoolean());

        using var page = await factory.CreateClient().GetAsync("/api/catalog/uk/categories/by-slug/zamky");
        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);
    }

    [Fact]
    public async Task Admin_HidesChildCategory_ThenParentPageNoLongerListsIt()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var admin = factory.CreateClientWithRole("SeoAdmin");
        var site = factory.CreateClient();

        using var before = JsonDocument.Parse(await site.GetStringAsync("/api/catalog/uk/categories/by-slug/furnitura"));
        Assert.Contains(before.RootElement.GetProperty("children").EnumerateArray(), child => child.GetProperty("id").GetInt32() == 2);

        using var hide = await admin.PutAsJsonAsync("/api/categories/2/site-visibility", new { isShownOnSite = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        using var after = JsonDocument.Parse(await site.GetStringAsync("/api/catalog/uk/categories/by-slug/furnitura"));
        Assert.DoesNotContain(after.RootElement.GetProperty("children").EnumerateArray(), child => child.GetProperty("id").GetInt32() == 2);
    }

    [Fact]
    public async Task Admin_SavesSanitizedContent_ManagerReadsIt_AndPublicPageShowsIt()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var admin = factory.CreateClientWithRole("SeoAdmin");
        using var manager = factory.CreateClientWithRole("Manager");

        using var save = await admin.PutAsJsonAsync("/api/categories/2/content/uk", new
        {
            seoTitle = "Замки врізні",
            bodyHtml = "<p onclick=\"x()\">Текст <strong>жирний</strong><script>alert(1)</script></p><a href=\"javascript:x\">x</a><a href=\"/uk/zamky\">ok</a>",
            faq = new[] { new { question = "Питання?", answer = "Відповідь." } }
        });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        using var saved = JsonDocument.Parse(await save.Content.ReadAsStringAsync());
        var body = saved.RootElement.GetProperty("bodyHtml").GetString()!;
        Assert.DoesNotContain("script", body);
        Assert.DoesNotContain("onclick", body);
        Assert.DoesNotContain("javascript", body);
        Assert.Contains("<strong>жирний</strong>", body);
        Assert.Contains("href=\"/uk/zamky\"", body);
        Assert.Equal(TestRoleAuthentication.DefaultUserId, saved.RootElement.GetProperty("updatedBy").GetString());

        using var read = await manager.GetAsync("/api/categories/2/content");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        using var page = await factory.CreateClient().GetAsync("/api/catalog/uk/categories/by-slug/zamky");
        using var pageBody = JsonDocument.Parse(await page.Content.ReadAsStringAsync());
        var content = pageBody.RootElement.GetProperty("content");
        Assert.Equal("Замки врізні", content.GetProperty("seoTitle").GetString());
        Assert.Equal("Питання?", content.GetProperty("faq")[0].GetProperty("question").GetString());
        Assert.Equal(JsonValueKind.Null,
            JsonDocument.Parse(await (await factory.CreateClient().GetAsync("/api/catalog/ru/categories/by-slug/zamky")).Content
                .ReadAsStringAsync()).RootElement.GetProperty("content").ValueKind);
    }

    [Fact]
    public async Task Admin_InvalidSlug_ReturnsBadRequest()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var admin = factory.CreateClientWithRole("SeoAdmin");

        using var invalid = await admin.PutAsJsonAsync("/api/categories/2/slug", new { slug = "Bad Slug" });
        using var taken = await admin.PutAsJsonAsync("/api/categories/2/slug", new { slug = "zamky-stari" });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, taken.StatusCode);
    }

    [Fact]
    public async Task PublicCategory_HistoryResolves_DeletedRedirectsToParent_UnknownIsNotFound()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var old = await client.GetAsync("/api/catalog/uk/categories/by-slug/zamki-2");
        using var oldBody = JsonDocument.Parse(await old.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, old.StatusCode);
        Assert.Equal("zamky", oldBody.RootElement.GetProperty("slug").GetString());
        Assert.Equal(2, oldBody.RootElement.GetProperty("productCount").GetInt32());
        Assert.Equal(100m, oldBody.RootElement.GetProperty("minPrice").GetDecimal());
        Assert.Equal(250m, oldBody.RootElement.GetProperty("maxPrice").GetDecimal());

        using var deleted = await client.GetAsync("/api/catalog/uk/categories/by-slug/staryi-rozdil");
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        using var deletedBody = JsonDocument.Parse(await deleted.Content.ReadAsStringAsync());
        Assert.Equal("furnitura", deletedBody.RootElement.GetProperty("redirectSlug").GetString());

        using var unknown = await client.GetAsync("/api/catalog/uk/categories/by-slug/nemaie");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        using var tree = await client.GetAsync("/api/catalog/uk/categories");
        using var treeBody = JsonDocument.Parse(await tree.Content.ReadAsStringAsync());
        var root = Assert.Single(treeBody.RootElement.EnumerateArray());
        Assert.Equal(2, root.GetProperty("productCount").GetInt32());
        Assert.Equal(["zamky"], root.GetProperty("children").EnumerateArray().Select(child => child.GetProperty("slug").GetString()));
    }

    [Fact]
    public async Task PublicProduct_HistoryResolves_DeletedPointsToCategory()
    {
        await using var db = Seed();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var old = await client.GetAsync("/api/catalog/uk/product/zamok-a-20");
        using var oldBody = JsonDocument.Parse(await old.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, old.StatusCode);
        Assert.Equal("zamok-a", oldBody.RootElement.GetProperty("productSlug").GetString());

        using var deleted = await client.GetAsync("/api/catalog/uk/product/zamok-c");
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        using var deletedBody = JsonDocument.Parse(await deleted.Content.ReadAsStringAsync());
        Assert.Equal("zamky", deletedBody.RootElement.GetProperty("redirectSlug").GetString());
        Assert.Equal("category", deletedBody.RootElement.GetProperty("redirectType").GetString());

        using var list = await client.GetAsync("/api/catalog/uk/nemaie/products");
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
    }

    [Fact]
    public async Task PublicProduct_ShowsTheRetailPriceOfTheLists_UnlessAPriceTypeIsAsked()
    {
        await using var db = Seed();
        db.ProductPrices.Add(ProductPrice.Create("000005513", ProductId.Create(20), PriceTypeId.Create(12), Money.Create(90m, CurrencyCode.Uah).Value).Value);
        db.ProductPrices.Add(ProductPrice.Create("000005513", ProductId.Create(20), PriceTypeId.Create(11), Money.Create(100m, CurrencyCode.Uah).Value).Value);
        await db.SaveChangesAsync();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var retail = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/product/zamok-a"));
        using var asked = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/product/zamok-a?priceTypeId=12"));

        Assert.Equal(100m, retail.RootElement.GetProperty("price").GetDecimal());
        Assert.Equal(90m, asked.RootElement.GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task PublicProduct_TakesAvailabilityFromTheCatalogList_NotFromAnyStockAboveZero()
    {
        await using var db = Seed();
        // Stock 5 above zero, but the list says not available (for example hardware with 2 or fewer).
        db.ProductListProjections.Remove(db.ProductListProjections.Single(row => row.ProductId == ProductId.Create(21)));
        db.ProductListProjections.Add(ProductListProjection.Create(ProductId.Create(21), "Замок Б", "Замок Б", "zamok-b", "",
            ProductCategoryId.Create(2), "zamky", inStock: false, isSale: false, isNew: false, exportToSite: true, retailPrice: 250m));
        await db.SaveChangesAsync();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var available = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/product/zamok-a"));
        using var unavailable = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/product/zamok-b"));

        Assert.True(available.RootElement.GetProperty("inStock").GetBoolean());
        Assert.False(unavailable.RootElement.GetProperty("inStock").GetBoolean());
    }

    private static CatalogDbContext Seed()
    {
        var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        AddCategory(db, 1, "Фурнітура", "furnitura", "n1", null);
        AddCategory(db, 2, "Замки", "zamky", "n1.n2", 1);
        AddCategory(db, 3, "Порожня", "porozhnia", "n1.n3", 1);
        var gone = AddCategory(db, 4, "Старий розділ", "staryi-rozdil", "n1.n4", 1);
        gone.MarkDeleted(Now);
        db.SlugHistory.Add(SlugHistoryEntry.Create(CatalogEntityType.Category, "zamki-2", 2, Now));
        db.SlugHistory.Add(SlugHistoryEntry.Create(CatalogEntityType.Category, "zamky-stari", 3, Now));

        AddProduct(db, 20, "Замок А", "zamok-a", 100m);
        AddProduct(db, 21, "Замок Б", "zamok-b", 250m);
        AddProduct(db, 22, "Замок В", "zamok-c", 300m).MarkDeleted(Now);
        db.SlugHistory.Add(SlugHistoryEntry.Create(CatalogEntityType.Product, "zamok-a-20", 20, Now));

        db.SaveChanges();
        return db;
    }

    private static ProductCategory AddCategory(CatalogDbContext db, int id, string name, string slug, string path, int? parentId)
    {
        var category = ProductCategory.Create(ProductCategoryId.Create(id), "000005513", name, slug, CategoryPath.Create(path),
            parentId is null ? null : ProductCategoryId.Create(parentId.Value)).Value;
        category.SetShownOnSite(true, DateTimeOffset.UtcNow);
        db.Categories.Add(category);
        return category;
    }

    private static Product AddProduct(CatalogDbContext db, int id, string name, string slug, decimal price)
    {
        var product = Product.Create(ProductId.Create(id), "000005513", name, slug, ProductCategoryId.Create(2),
            Now, 5, 1, false, false, true).Value;
        db.Products.Add(product);
        if (id != 22)
        {
            db.ProductListProjections.Add(ProductListProjection.Create(product.Id, name, name, slug, product.Photo,
                ProductCategoryId.Create(2), "zamky", inStock: true, isSale: false, isNew: false, exportToSite: true, retailPrice: price));
        }

        return product;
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
