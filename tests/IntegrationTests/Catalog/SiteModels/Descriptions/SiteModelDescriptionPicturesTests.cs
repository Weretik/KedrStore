using global::Catalog.Application.Features.SiteModels.Shared;
using global::Catalog.Domain.Groups;
using global::Catalog.Domain.Groups.Texts;
using global::Catalog.Infrastructure.Integrations.Html;
using global::Catalog.Infrastructure.Persistence;
using IntegrationTests.Catalog.ProductMedia;
using IntegrationTests.Platform.Caching;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.SiteModels.Descriptions;

public sealed class SiteModelDescriptionPicturesTests
{
    [Fact]
    public async Task ReplacedFile_GetsItsNewAddress_AndADeletedOneLeavesTheText()
    {
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var library = new FakeProductMediaLibrary();
        library.Add(2, "library/old.webp");
        library.Add(20, "library/other.webp");
        var cleaner = new SiteModelDescriptionCleaner(library);
        await AddTextAsync(db, cleaner, 1, "<p>Текст</p><img data-media-file-id=\"2\">");
        await AddTextAsync(db, cleaner, 2, "<img data-media-file-id=\"20\">");
        var pictures = new SiteModelDescriptionPictures(db, new TestRepository<ProductGroupText>(db), cleaner,
            NoReadCache.Instance, TimeProvider.System);

        library.Add(2, "library/new.webp");
        await pictures.RefreshAsync(2, CancellationToken.None);
        Assert.Contains("/library/new.webp", await HtmlOfAsync(db, 1));

        library.Files.Remove(2);
        await pictures.RefreshAsync(2, CancellationToken.None);
        Assert.Equal("<p>Текст</p>", await HtmlOfAsync(db, 1));
        Assert.Contains("/library/other.webp", await HtmlOfAsync(db, 2));
    }

    private static async Task AddTextAsync(CatalogDbContext db, SiteModelDescriptionCleaner cleaner, int modelId,
        string html)
    {
        var clean = await cleaner.CleanAsync(html, CancellationToken.None);
        var text = ProductGroupText.Create(ProductGroupId.Create(modelId), "uk", DateTimeOffset.UtcNow);
        text.ChangeDescription(ProductGroupDescription.Create(clean.Html, clean.Text).Value, DateTimeOffset.UtcNow);
        db.ProductGroupTexts.Add(text);
        await db.SaveChangesAsync();
    }

    private static async Task<string> HtmlOfAsync(CatalogDbContext db, int modelId)
        => (await db.ProductGroupTexts.AsNoTracking()
            .SingleAsync(text => text.GroupId == ProductGroupId.Create(modelId))).DescriptionHtml;
}
