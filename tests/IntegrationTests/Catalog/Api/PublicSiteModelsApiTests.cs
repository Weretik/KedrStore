using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.Products.Shared;
using System.Net;
using System.Text.Json;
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
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static IntegrationTests.Catalog.Attributes.AttributeImportTestSupport;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.Api;

/// <summary>Spec catalog/007 stage 5 over HTTP: anonymous model lists, the model page, and the old product address.</summary>
public sealed class PublicSiteModelsApiTests
{
    private static async Task<CatalogDbContext> SeedAsync()
    {
        var db = CreateContext();
        AddCategory(db, 10);
        foreach (var id in new[] { 1, 2 })
        {
            AddProduct(db, id, 10, $"Ручка {id}");
            db.ProductListProjections.Add(ProductListProjection.Create(ProductId.Create(id), $"Ручка {id}",
                $"Ручка {id}", $"product-{id}", "", ProductCategoryId.Create(10), "katehoriia-10", inStock: true,
                isSale: false, isNew: false, exportToSite: true, retailPrice: 100m + id));
        }

        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Anonymous_ListsModels_OpensAModel_AndResolvesAProductAddress()
    {
        await using var db = await SeedAsync();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var list = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/katehoriia-10/models?sort=name_asc"));
        Assert.True(list.RootElement.GetProperty("isFinalCategory").GetBoolean());
        Assert.Equal(["product-1", "product-2"], list.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("slug").GetString()));

        using var search = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/models?search=2"));
        Assert.Equal("product-2", search.RootElement.GetProperty("exactMatch").GetProperty("modelSlug").GetString());

        using var model = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/ru/model/product-1"));
        Assert.Equal("Ручка 1", model.RootElement.GetProperty("name").GetString());
        Assert.False(model.RootElement.GetProperty("isAccepted").GetBoolean());

        using var address = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/product/product-2/model"));
        Assert.Equal("katehoriia-10", address.RootElement.GetProperty("categorySlug").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/catalog/uk/model/nemaie")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/catalog/uk/nemaie/models")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/catalog/uk/models?sort=random")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.GetAsync("/api/catalog/uk/katehoriia-10/models?filter=bez-dvokrapky")).StatusCode);
    }

    [Fact]
    public async Task ModelOfAClosedCategory_IsMarkedClosedFromSearch_AndAProductOfItsOwnHasNoChangeDate_SpecCatalog010()
    {
        await using var db = await SeedAsync();
        var category = await db.Categories.SingleAsync(item => item.Id == ProductCategoryId.Create(10));
        category.SetClosedFromSearch(true, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var model = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/model/product-1"));
        Assert.True(model.RootElement.GetProperty("isClosedFromSearch").GetBoolean());

        using var list = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/katehoriia-10/models"));
        Assert.All(list.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal(JsonValueKind.Null, item.GetProperty("updatedAt").ValueKind));
    }

    [Fact]
    public async Task MerchantFeed_ListsOnlyProductsWithAPriceAndAPhoto_SpecCatalog013()
    {
        await using var db = await SeedAsync();
        AddProduct(db, 3, 10, "Ручка 3");
        db.ProductListProjections.Add(ProductListProjection.Create(ProductId.Create(3), "Ручка 3", "Ручка 3",
            "product-3", "https://cdn.example/3.jpg", ProductCategoryId.Create(10), "katehoriia-10", inStock: true,
            isSale: false, isNew: false, exportToSite: true, retailPrice: 150m));
        await db.SaveChangesAsync();
        using var factory = CreateFactory(db);
        using var client = factory.CreateClient();

        using var feed = JsonDocument.Parse(await client.GetStringAsync("/api/catalog/uk/merchant-feed"));
        var item = Assert.Single(feed.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(3, item.GetProperty("id").GetInt32());
        Assert.Equal("product-3", item.GetProperty("modelSlug").GetString());
        Assert.Equal(150m, item.GetProperty("price").GetDecimal());
        Assert.Equal(string.Empty, item.GetProperty("description").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/catalog/en/merchant-feed")).StatusCode);

        // The whole catalogue in one answer is an export: its own policy wins over the group's PublicRead (R-05).
        var endpoint = factory.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .Single(item => item.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.IEndpointNameMetadata>()?.EndpointName
                            == "getPublicMerchantFeed");
        Assert.Equal("HeavyOperation",
            endpoint.Metadata.GetMetadata<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>()?.PolicyName);
    }

    private static WebApplicationFactory<Program> CreateFactory(CatalogDbContext db)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IReadCatalogDbContext>();
                services.RemoveAll<CatalogDbContext>();
                services.AddSingleton(db);
                services.AddSingleton<IReadCatalogDbContext>(db);
            });
        });
}
