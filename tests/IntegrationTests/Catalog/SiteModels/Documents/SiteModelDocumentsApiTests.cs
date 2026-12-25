using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.Products.Shared;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Members;
using Catalog.Domain.Products;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.Media;
using IntegrationTests.TestSupport.Api;
using Media.Application.Abstractions.Persistence;
using Media.Application.Abstractions.Storage;
using Media.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static IntegrationTests.Catalog.Attributes.AttributeImportTestSupport;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.SiteModels.Documents;

/// <summary>Spec catalog/016 over HTTP, through the real Media store on an in-memory CDN.</summary>
public sealed class SiteModelDocumentsApiTests
{
    private const string Base = "/api/admin/site-models";
    private static readonly byte[] Pdf = "%PDF-1.7 test"u8.ToArray();

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.OK)]
    public async Task Documents_AreForCatalogStaff(string? role, HttpStatusCode expected)
    {
        await using var db = CreateContext();
        var modelId = await SeedAsync(db);
        using var factory = CreateFactory(db, new FakeMediaStorage());
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        Assert.Equal(expected, (await client.GetAsync($"{Base}/{modelId}/documents")).StatusCode);
        Assert.Equal(expected, (await client.PutAsJsonAsync($"{Base}/{modelId}/documents",
            new { items = Array.Empty<object>() })).StatusCode);
        Assert.Equal(expected, (await client.PostAsync($"{Base}/document-files", Form(Pdf))).StatusCode);
    }

    [Fact]
    public async Task UploadedPdf_AfterTheSave_IsOnThePublicPage_ButNotInTheMediaLibrary_SC01()
    {
        await using var db = CreateContext();
        var modelId = await SeedAsync(db);
        var cdn = new FakeMediaStorage();
        using var factory = CreateFactory(db, cdn);
        using var manager = factory.CreateClientWithRole("Manager");

        var file = await JsonAsync(await manager.PostAsync($"{Base}/document-files", Form(Pdf)));
        var fileId = file.GetProperty("fileId").GetInt64();
        Assert.Equal("instr.pdf", file.GetProperty("fileName").GetString());
        Assert.StartsWith("model-documents/", Assert.Single(cdn.Files.Keys), StringComparison.Ordinal);

        var saved = await JsonAsync(await manager.PutAsJsonAsync($"{Base}/{modelId}/documents",
            new { version = 0, items = new[] { new { fileId, titleUk = "Інструкція з монтажу", titleRu = "" } } }));
        Assert.Equal("Інструкція з монтажу", Assert.Single(saved.GetProperty("items").EnumerateArray())
            .GetProperty("titleUk").GetString());

        // No Russian title: the Russian page shows the Ukrainian one (R-03).
        using var page = JsonDocument.Parse(await factory.CreateClient().GetStringAsync("/api/catalog/ru/model/zamok-kedr"));
        var document = Assert.Single(page.RootElement.GetProperty("documents").EnumerateArray());
        Assert.Equal("Інструкція з монтажу", document.GetProperty("title").GetString());
        Assert.Equal(Pdf.Length, document.GetProperty("sizeBytes").GetInt64());
        Assert.StartsWith("https://images-kedr.cdn.express/model-documents/", document.GetProperty("url").GetString());

        // R-08: the picture library neither lists the PDF nor changes it.
        var library = await JsonAsync(await manager.GetAsync("/api/admin/media/files"));
        Assert.Equal(0, library.GetProperty("totalCount").GetInt32());
        var tree = await JsonAsync(await manager.GetAsync("/api/admin/media/folders"));
        Assert.Equal(0, tree.GetProperty("totalFileCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await manager.GetAsync($"/api/admin/media/files/{fileId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await manager.PutAsJsonAsync($"/api/admin/media/files/{fileId}",
            new { fileName = "x.pdf", folderId = (long?)null })).StatusCode);
    }

    [Fact]
    public async Task Upload_TakesOnlyPdf_AndAnswers503WithoutCdn_SC03()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        using var factory = CreateFactory(db, new FakeMediaStorage());
        using var manager = factory.CreateClientWithRole("Manager");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await manager.PostAsync($"{Base}/document-files", Form("not a pdf"u8.ToArray()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsync($"{Base}/document-files", Form([]))).StatusCode);

        using var offline = CreateFactory(db, new FakeMediaStorage(isConfigured: false));
        using var offlineManager = offline.CreateClientWithRole("Manager");
        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            (await offlineManager.PostAsync($"{Base}/document-files", Form(Pdf))).StatusCode);
    }

    [Fact]
    public async Task Save_WithoutAUkrainianTitle_AnswersValidationProblem_R03()
    {
        await using var db = CreateContext();
        var modelId = await SeedAsync(db);
        using var factory = CreateFactory(db, new FakeMediaStorage());
        using var manager = factory.CreateClientWithRole("Manager");

        using var response = await manager.PutAsJsonAsync($"{Base}/{modelId}/documents",
            new { items = new[] { new { fileId = 1, titleUk = " " } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Напишіть назву українською.",
            JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors")
                .EnumerateObject().SelectMany(error => error.Value.EnumerateArray()).Select(error => error.GetString()));
    }

    private static async Task<int> SeedAsync(CatalogDbContext db)
    {
        AddCategory(db, 10);
        AddProduct(db, 1, 10, "Замок");
        db.ProductListProjections.Add(ProductListProjection.Create(ProductId.Create(1), "Замок", "Замок", "product-1",
            "", ProductCategoryId.Create(10), "katehoriia-10", inStock: true, isSale: false, isNew: false,
            exportToSite: true, retailPrice: 100m));
        var model = ProductGroup.CreateManual(ProductCategoryId.Create(10), "Замок KEDR", "zamok-kedr",
            DateTimeOffset.UtcNow).Value;
        db.ProductGroups.Add(model);
        await db.SaveChangesAsync();
        db.ProductGroupMembers.Add(ProductGroupMember.CreatePinned(ProductId.Create(1), model.Id, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
        return model.Id.Value;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static MultipartFormDataContent Form(byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent { { file, "file", "instr.pdf" } };
    }

    private static WebApplicationFactory<Program> CreateFactory(CatalogDbContext catalog, FakeMediaStorage cdn)
    {
        var media = new MediaDbContext(new DbContextOptionsBuilder<MediaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.AddTestRoleAuthentication();
                services.RemoveAll<IReadCatalogDbContext>();
                services.RemoveAll<CatalogDbContext>();
                services.AddSingleton(catalog);
                services.AddSingleton<IReadCatalogDbContext>(catalog);
                services.RemoveAll<IReadMediaDbContext>();
                services.RemoveAll<MediaDbContext>();
                services.AddSingleton(media);
                services.AddSingleton<IReadMediaDbContext>(media);
                services.RemoveAll<IMediaStorage>();
                services.AddSingleton<IMediaStorage>(cdn);
            });
        });
    }
}
