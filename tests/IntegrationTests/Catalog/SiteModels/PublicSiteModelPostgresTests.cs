using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.Products.Shared;
using Catalog.Application.Features.SiteModels.Shared.Public;
using Catalog.Application.Features.SiteModels.Queries.GetPublicSiteModels;
using Catalog.Application.Features.OneCSync.Mapping;
using Catalog.Application.Features.Slugs.Shared;
using Catalog.Contracts.SiteModels.Public;
using Catalog.Domain.Categories;
using Catalog.Domain.Categories.Content;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Slugs;
using Catalog.Domain.Attributes;
using Catalog.Domain.Groups;
using Catalog.Domain.Attributes;
using Catalog.Domain.Groups;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Attributes;
using Catalog.Domain.Categories;
using Catalog.Domain.Groups;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Slugs;
using IntegrationTests.Catalog.ProductMedia;
using IntegrationTests.Catalog.SiteModels.Documents;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Catalog.Domain.Attributes.ProductValues;
using Catalog.Domain.Groups.Members;
using Catalog.Domain.Attributes.Enums;

namespace IntegrationTests.Catalog.SiteModels;

/// <summary>The public model catalog reads and filters on real PostgreSQL (spec catalog/007 stage 5).</summary>
[Collection(CatalogPostgresCollection.Name)]
public sealed class PublicSiteModelPostgresTests(CatalogPostgresFixture postgres)
{
    private const string Root = "000005513";
    private static readonly DateTimeOffset Now = new(2026, 11, 5, 0, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Reader_BuildsModelsAndFilters_FromTheDatabase()
    {
        postgres.SkipIfUnavailable();
        await using (var db = postgres.CreateContext())
        {
            await db.Database.ExecuteSqlRawAsync(
                """TRUNCATE catalog."CatalogProductGroups", catalog."CatalogAttributes", catalog."ProductMedia", catalog."ProductListProjections", catalog."ProductPrices", catalog."ProductTranslations", catalog."Products", catalog."CatalogSlugHistory", catalog."CategoryFaqItems", catalog."CategoryContents", catalog."ProductCategories" CASCADE;""");
            var category = ProductCategory.Create(ProductCategoryId.Create(10), Root, "Завіси", "zavisy", CategoryPath.Create("n10")).Value;
            category.SetShownOnSite(true, DateTimeOffset.UtcNow);
            db.Categories.Add(category);
            foreach (var id in new[] { 801, 802, 803 })
            {
                var product = Product.Create(ProductId.Create(id), Root, $"Завіса {id}", $"zavisa-{id}",
                    ProductCategoryId.Create(10), Now, 5, 1, false, false, true).Value;
                db.Products.Add(product);
                db.ProductListProjections.Add(ProductListProjection.Create(product.Id, product.Name, product.Name,
                    product.ProductSlug, string.Empty, ProductCategoryId.Create(10), "zavisy",
                    inStock: true, isSale: false, isNew: false, exportToSite: true, retailPrice: id));
            }

            var side = CatalogAttribute.Create("side", "Сторона", AttributeKind.Enum, null, "storona", true, true, 1, Now).Value;
            db.Attributes.Add(side);
            await db.SaveChangesAsync();
            var left = side.AddValue("L", "Ліва", "liva", 1, Now).Value;
            var right = side.AddValue("R", "Права", "prava", 2, Now).Value;
            var model = ProductGroup.CreateManual(ProductCategoryId.Create(10), "Завіса KEDR", "zavisa-kedr", Now).Value;
            db.ProductGroups.Add(model);
            db.CategoryAttributes.Add(CategoryAttribute.Create(ProductCategoryId.Create(10), side.Id, true, 1, Now));
            await db.SaveChangesAsync();

            db.ProductGroupMembers.AddRange(ProductGroupMember.CreatePinned(ProductId.Create(801), model.Id, Now),
                ProductGroupMember.CreatePinned(ProductId.Create(802), model.Id, Now));
            model.SetAxes([side.Id]);
            db.ProductAttributeValues.AddRange(
                ProductAttributeValue.CreateManual(ProductId.Create(801), side.Id, 0, left.Id, null, Now).Value,
                ProductAttributeValue.CreateManual(ProductId.Create(802), side.Id, 0, right.Id, null, Now).Value,
                ProductAttributeValue.CreateManual(ProductId.Create(803), side.Id, 0, left.Id, null, Now).Value);
            await db.SaveChangesAsync();
        }

        await using var context = postgres.CreateContext();
        var reader = new PublicModelCatalogReader(context, new FakeProductMediaLibrary(), new FakeModelDocumentFiles(), Options.Create(new RootCategoryId
        {
            DoorsRootCategoryId = "000007226", HardwareRootCategoryId = Root, CosmosRootCategoryId = "Космос",
            CosmosCategoryId = 920000
        }), new PublicModelCatalogCache(TimeProvider.System));
        var result = await new GetPublicSiteModelsHandler(reader, new SlugService(context))
            .Handle(new GetPublicSiteModelsQuery("uk", "zavisy", new GetPublicSiteModelsRequest
            {
                Filter = ["storona:prava"]
            }), CancellationToken.None);

        var card = Assert.Single(result.Value.Items);
        Assert.Equal(("zavisa-kedr", 802m), (card.Slug, card.PriceFrom));
        var filter = Assert.Single(result.Value.Filters);
        Assert.Equal([("liva", 2), ("prava", 1)], filter.Values.Select(value => (value.Slug, value.Count)));
    }
}
