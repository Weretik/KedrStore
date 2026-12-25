using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers;
using global::Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;
using global::Catalog.Application.Features.SiteModelDocuments.Shared;
using global::Catalog.Contracts.SiteModels;
using global::Catalog.Domain.Categories;
using global::Catalog.Domain.Groups;
using global::Catalog.Infrastructure.Persistence.Groups.Documents;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntegrationTests.Catalog.SiteModels.Documents;

/// <summary>Saving a model's documents on real PostgreSQL (spec catalog/016): identity, versions, races, files.</summary>
[Collection(CatalogPostgresCollection.Name)]
public sealed class SiteModelDocumentsPostgresTests(CatalogPostgresFixture postgres)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 0, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Save_AddsRenamesReordersReplacesAndRemoves_KeepingIds_SC02()
    {
        postgres.SkipIfUnavailable();
        var modelId = await SeedModelAsync("documents-a");
        var files = new FakeModelDocumentFiles();

        var first = (await SaveAsync(modelId, files, 0,
            Item(null, files.Add(101), "Інструкція", "Инструкция"), Item(null, files.Add(102), "Схема"))).Value;
        Assert.Equal(["Інструкція", "Схема"], first.Items.Select(item => item.TitleUk));
        Assert.NotEqual(0u, first.Version);
        Assert.Equal(("101.pdf", 1101L), (first.Items[0].FileName, first.Items[0].SizeBytes));

        // «Схема» goes first with a new name; «Інструкція» gets a new file and keeps its ID.
        var second = (await SaveAsync(modelId, files, first.Version,
            Item(first.Items[1].Id, 102, "Схема врізки"), Item(first.Items[0].Id, files.Add(103), "Інструкція"))).Value;
        Assert.Equal([(first.Items[1].Id, 102L, "Схема врізки"), (first.Items[0].Id, 103L, "Інструкція")],
            second.Items.Select(item => (item.Id, item.FileId, item.TitleUk)));
        Assert.Equal([102L, 103L], files.Files.Keys.Order());

        var repeat = (await SaveAsync(modelId, files, second.Version,
            second.Items.Select(item => Item(item.Id, item.FileId, item.TitleUk)).ToArray())).Value;
        Assert.Equal(second.Version, repeat.Version);

        var empty = (await SaveAsync(modelId, files, second.Version)).Value;
        Assert.Empty(empty.Items);
        Assert.Empty(files.Files);
    }

    [SkippableFact]
    public async Task Save_OverANewerVersion_AnswersConflict_AndKeepsTheFiles_SC04()
    {
        postgres.SkipIfUnavailable();
        var modelId = await SeedModelAsync("documents-b");
        var files = new FakeModelDocumentFiles();
        var first = (await SaveAsync(modelId, files, 0, Item(null, files.Add(201), "Інструкція"))).Value;
        Assert.True((await SaveAsync(modelId, files, first.Version, Item(first.Items[0].Id, 201, "Нова назва"))).IsSuccess);

        var stale = await SaveAsync(modelId, files, first.Version);
        var fromEmptyForm = await SaveAsync(modelId, files, 0, Item(null, files.Add(202), "Друга"));

        Assert.Equal(ResultStatus.Conflict, stale.Status);
        Assert.Equal(ResultStatus.Conflict, fromEmptyForm.Status);
        Assert.Contains(201L, files.Files.Keys);
    }

    [SkippableFact]
    public async Task TwoFirstSavesAtOnce_OneWins_TheOtherAnswersConflict_SC04()
    {
        postgres.SkipIfUnavailable();
        var modelId = await SeedModelAsync("documents-c");
        var files = new FakeModelDocumentFiles();
        files.Add(301);
        files.Add(302);

        // Both read «no documents yet» before either saves.
        await using var slowDb = postgres.CreateContext();
        var slow = new ProductGroupDocumentListStore(slowDb);
        Assert.Null(await slow.FindAsync(ProductGroupId.Create(modelId), default));
        Assert.True((await SaveAsync(modelId, files, 0, Item(null, 301, "Перша"))).IsSuccess);

        var late = global::Catalog.Domain.Groups.Documents.ProductGroupDocumentList.Create(ProductGroupId.Create(modelId), Now);
        Assert.False(await slow.TrySaveAsync(late, default));
    }

    [SkippableFact]
    public async Task Save_RefusesUnknownFiles_FilesOfAnotherModel_AndProposedModels_SC03()
    {
        postgres.SkipIfUnavailable();
        var modelId = await SeedModelAsync("documents-d");
        var other = await SeedModelAsync("documents-e");
        var proposed = await SeedModelAsync("documents-f", accepted: false);
        var files = new FakeModelDocumentFiles();
        Assert.True((await SaveAsync(other, files, 0, Item(null, files.Add(401), "Чужий"))).IsSuccess);

        Assert.Equal(ResultStatus.Invalid, (await SaveAsync(modelId, files, 0, Item(null, 999, "Нема"))).Status);
        Assert.Equal(ResultStatus.Invalid, (await SaveAsync(modelId, files, 0, Item(null, 401, "Чужий"))).Status);
        Assert.Equal(ResultStatus.Conflict,
            (await SaveAsync(proposed, files, 0, Item(null, files.Add(402), "Файл"))).Status);
        Assert.Equal(ResultStatus.NotFound, (await SaveAsync(int.MaxValue, files, 0)).Status);
    }

    [SkippableFact]
    public async Task Save_SucceedsWhenTheCdnFailsToDelete_R07()
    {
        postgres.SkipIfUnavailable();
        var modelId = await SeedModelAsync("documents-g");
        var files = new FakeModelDocumentFiles { FailsToDelete = true };
        var first = (await SaveAsync(modelId, files, 0, Item(null, files.Add(501), "Інструкція"))).Value;

        var removed = await SaveAsync(modelId, files, first.Version);

        Assert.True(removed.IsSuccess);
        Assert.Empty(removed.Value.Items);
    }

    private static SetSiteModelDocumentItem Item(int? id, long fileId, string titleUk, string? titleRu = null)
        => new() { Id = id, FileId = fileId, TitleUk = titleUk, TitleRu = titleRu };

    private async Task<Result<SiteModelDocumentsDto>> SaveAsync(int modelId, FakeModelDocumentFiles files,
        uint? version, params SetSiteModelDocumentItem[] items)
    {
        await using var db = postgres.CreateContext();
        return await new SetSiteModelDocumentsHandler(db, new ProductGroupDocumentListStore(db), files,
                new SiteModelDocumentsReader(db, files), TimeProvider.System,
                NullLogger<SetSiteModelDocumentsHandler>.Instance)
            .Handle(new SetSiteModelDocumentsCommand(modelId,
                new SetSiteModelDocumentsRequest { Version = version, Items = items }), default);
    }

    private async Task<int> SeedModelAsync(string slug, bool accepted = true)
    {
        await using var db = postgres.CreateContext();
        var categoryId = ProductCategoryId.Create(30);
        if (!await db.Categories.AnyAsync(category => category.Id == categoryId))
            db.Categories.Add(ProductCategory.Create(categoryId, "000005530", "Замки", "zamky-doc",
                CategoryPath.Create("n30")).Value);
        await db.ProductGroups.Where(group => group.Slug == slug).ExecuteDeleteAsync();
        var model = accepted
            ? ProductGroup.CreateManual(categoryId, "Замок", slug, Now).Value
            : ProductGroup.CreateAutomatic(categoryId, "Замок", slug, slug, Now).Value;
        db.ProductGroups.Add(model);
        await db.SaveChangesAsync();
        return model.Id.Value;
    }
}
