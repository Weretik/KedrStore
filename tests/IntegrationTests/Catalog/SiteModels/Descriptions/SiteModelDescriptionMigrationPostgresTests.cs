using BuildingBlocks.Domain.Identifiers;
using global::Catalog.Application.Features.SiteModels.Commands.SetSiteModelText;
using global::Catalog.Application.Features.SiteModels.Shared;
using global::Catalog.Application.Features.SiteModels.Shared.State;
using global::Catalog.Contracts.SiteModels;
using global::Catalog.Domain.Categories;
using global::Catalog.Domain.Groups;
using global::Catalog.Domain.Groups.Texts;
using global::Catalog.Infrastructure.Integrations.Html;
using global::Catalog.Infrastructure.Persistence;
using IntegrationTests.Catalog.ProductMedia;
using IntegrationTests.Platform.Caching;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.SiteModels.Descriptions;

/// <summary>Descriptions typed as plain text before the formatting existed keep their words and paragraphs.</summary>
[Collection(CatalogPostgresCollection.Name)]
public sealed class SiteModelDescriptionMigrationPostgresTests(CatalogPostgresFixture postgres)
{
    private const string PreviousMigration = "20261214134548_ProductSiteVisibility";
    private const string SavedText = "Завіса 110 < 120 мм & \"тиха\".\r\n\r\nПереваги:\n   \nСталь\nЛатунь ";
    private const string ExpectedHtml =
        "<p>Завіса 110 &lt; 120 мм &amp; \"тиха\".</p><p>Переваги:</p><p>Сталь<br>Латунь</p>";

    [SkippableFact]
    public async Task PlainDescription_BecomesTheSameHtml_ByTheMigrationAndByASaveWithoutHtml()
    {
        postgres.SkipIfUnavailable();
        var connection = new NpgsqlConnectionStringBuilder(postgres.ConnectionString)
        {
            Database = $"model_description_{Guid.NewGuid():N}"
        }.ConnectionString;

        await using var db = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connection).Options);
        try
        {
            await db.Database.MigrateAsync(PreviousMigration);
            var modelId = await SeedModelAsync(db);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO catalog."CatalogProductGroupTexts"
                    ("GroupId", "Language", "ShortDescription", "Description", "SeoTitle", "SeoDescription", "UpdatedAt")
                VALUES ({modelId}, 'uk', '', {SavedText}, '', '', now()), ({modelId}, 'ru', 'Коротко', '', '', '', now())
                """);

            await db.Database.MigrateAsync();

            var texts = await db.ProductGroupTexts.AsNoTracking().ToDictionaryAsync(text => text.Language);
            Assert.Equal((ExpectedHtml, SavedText), (texts["uk"].DescriptionHtml, texts["uk"].Description));
            Assert.Equal(string.Empty, texts["ru"].DescriptionHtml);

            var saved = await new SetSiteModelTextHandler(db, new TestRepository<ProductGroupText>(db),
                    new SiteModelReader(new SiteModelStateReader(db, NoReadCache.Instance)),
                    new SiteModelDescriptionCleaner(new FakeProductMediaLibrary()), TimeProvider.System)
                .Handle(new SetSiteModelTextCommand(modelId, "ru",
                    new SetSiteModelTextRequest { Description = SavedText }, CanEditSeo: true), CancellationToken.None);
            Assert.Equal(ExpectedHtml, saved.Value.Texts.Single(text => text.Language == "ru").DescriptionHtml);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<int> SeedModelAsync(CatalogDbContext db)
    {
        db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(20), "000005520", "Завіси", "zavisy",
            CategoryPath.Create("n20")).Value);
        var model = ProductGroup.CreateManual(ProductCategoryId.Create(20), "Модель", "model", DateTimeOffset.UtcNow).Value;
        db.ProductGroups.Add(model);
        await db.SaveChangesAsync();
        return model.Id.Value;
    }
}
