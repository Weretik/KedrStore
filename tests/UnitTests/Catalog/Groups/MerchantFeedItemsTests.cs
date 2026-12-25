using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;
using Catalog.Application.Features.SiteModels.Shared.Public;
using Catalog.Domain.Attributes;
using Catalog.Domain.Attributes.Enums;
using Catalog.Domain.Attributes.ValueObjects;
using Catalog.Domain.Categories;
using Catalog.Domain.Groups;
using Catalog.Domain.Products;

namespace UnitTests.Catalog.Groups;

/// <summary>Which on-site products go into the Google Merchant feed and what each carries (spec catalog/013).</summary>
public sealed class MerchantFeedItemsTests
{
    private static readonly ProductCategoryId Root = ProductCategoryId.Create(1);
    private static readonly ProductCategoryId Handles = ProductCategoryId.Create(2);
    private static readonly ProductCategoryId Closed = ProductCategoryId.Create(3);
    private static readonly ProductGroupId ModelId = ProductGroupId.Create(10);
    private static readonly AttributeId Color = AttributeId.Create(5);
    private static readonly AttributeValueId Black = AttributeValueId.Create(50);

    [Fact]
    public void ProductWithPriceAndPhoto_CarriesModelTextAndVariantAddress_SC01()
    {
        var item = Assert.Single(MerchantFeedItems.Build(Catalog(), "uk"), item => item.Id == 101);

        Assert.Equal("Ручка Алта чорна", item.Title);
        Assert.Equal("Опис для пошуку", item.Description);
        Assert.Equal("alta", item.ModelSlug);
        Assert.Equal("chorny", item.Selection["color"]);
        Assert.Equal("alta", item.GroupId);
        Assert.Equal("https://cdn/101.jpg", item.Photo);
        Assert.Equal(250m, item.Price);
        Assert.True(item.InStock);
        Assert.Equal(["Фурнітура", "Ручки"], item.CategoryPath);
        Assert.Equal("Apecs", item.Brand);
    }

    [Fact]
    public void ProductWithoutPriceOrPhoto_IsLeftOut_SC02()
    {
        var ids = MerchantFeedItems.Build(Catalog(), "uk").Select(item => item.Id).ToList();

        Assert.DoesNotContain(103, ids);
        Assert.DoesNotContain(104, ids);
    }

    [Fact]
    public void ProductOfCategoryClosedFromSearch_IsLeftOut_SC03()
    {
        Assert.DoesNotContain(MerchantFeedItems.Build(Catalog(), "uk"), item => item.Id == 105);
    }

    [Fact]
    public void ProductOfItsOwn_HasEmptyDescriptionNoGroupAndItsSlug_SC04()
    {
        var item = Assert.Single(MerchantFeedItems.Build(Catalog(), "uk"), item => item.Id == 106);

        Assert.Equal(string.Empty, item.Description);
        Assert.Null(item.GroupId);
        Assert.Equal("zamok-106", item.ModelSlug);
        Assert.Empty(item.Selection);
        Assert.False(item.InStock);
        Assert.Null(item.Brand);
    }

    [Fact]
    public void Description_FallsBackToShortThenFullText_AndRussianToUkrainian_R03()
    {
        var catalog = Catalog(texts:
        [
            new PublicModelTextFacts(ModelId, "uk", "Короткий опис", "Повний опис", "<p>Повний опис</p>", "", ""),
            new PublicModelTextFacts(ModelId, "ru", "", "", "", "", "")
        ]);

        Assert.Equal("Короткий опис", MerchantFeedItems.Build(catalog, "ru").First(item => item.Id == 101).Description);
    }

    [Fact]
    public void ModelProductWithoutItsOwnAxisValues_IsLeftOut_R07()
    {
        // 102 has no color, so the model page without a query shows 101 and Google would see another price.
        Assert.DoesNotContain(MerchantFeedItems.Build(Catalog(), "uk"), item => item.Id == 102);
    }

    [Fact]
    public void Items_AreOrderedByCode_R04()
    {
        var ids = MerchantFeedItems.Build(Catalog(), "uk").Select(item => item.Id).ToList();

        Assert.Equal([101, 106], ids);
    }

    private static PublicModelCatalog Catalog(IReadOnlyList<PublicModelTextFacts>? texts = null)
    {
        var products = new[]
        {
            Product(106, "Замок 106", Handles, "https://cdn/106.jpg", 90m, inStock: false, slug: "zamok-106"),
            Product(101, "Ручка Алта чорна", Handles, "https://cdn/101.jpg", 250m),
            Product(102, "Ручка Алта біла", Handles, "https://cdn/102.jpg", 260m),
            Product(103, "Ручка без ціни", Handles, "https://cdn/103.jpg", null),
            Product(104, "Ручка без фото", Handles, "", 100m),
            Product(105, "Знята з асортименту", Closed, "https://cdn/105.jpg", 70m)
        }.ToDictionary(product => product.Id);

        var alta = new PublicModelFacts("alta", "Алта", Handles, ModelId, ProductId.Create(101),
            [ProductId.Create(101), ProductId.Create(102), ProductId.Create(103), ProductId.Create(104)], [Color]);
        var own106 = new PublicModelFacts("zamok-106", "Замок 106", Handles, null, ProductId.Create(106),
            [ProductId.Create(106)], []);
        var own105 = new PublicModelFacts("product-105", "Знята з асортименту", Closed, null, ProductId.Create(105),
            [ProductId.Create(105)], []);
        var models = new[] { alta, own106, own105 };

        return new PublicModelCatalog
        {
            Products = products,
            Models = models,
            ModelBySlug = models.ToDictionary(model => model.Slug),
            ModelOfProduct = models.SelectMany(model => model.Products.Select(id => (id, model)))
                .ToDictionary(pair => pair.id, pair => pair.model),
            Values = new[] { (Id: ProductId.Create(101), Value: new PublicProductValueFacts(Color, 0, Black, null)) }
                .ToLookup(pair => pair.Id, pair => pair.Value),
            Attributes = new Dictionary<AttributeId, PublicAttributeFacts>
            {
                [Color] = new(Color, "color", "color", "Колір", "Цвет", AttributeKind.Enum, null, 0)
            },
            Dictionary = new Dictionary<AttributeValueId, PublicValueFacts>
            {
                [Black] = new(Black, Color, "chorny", "Чорний", "Черный", 0, "#000000", null)
            },
            Categories = new Dictionary<ProductCategoryId, PublicCategoryFacts>
            {
                [Root] = new(Root, null, "furnitura", "Фурнітура", "Фурнитура"),
                [Handles] = new(Handles, Root, "ruchky", "Ручки", "Ручки"),
                [Closed] = new(Closed, Root, "vyvedeni", "Виведені", "Выведенные", IsClosedFromSearch: true)
            },
            CategoryFilters = Array.Empty<PublicCategoryFilterFacts>().ToLookup(filter => filter.CategoryId),
            Texts = (texts ?? [new PublicModelTextFacts(ModelId, "uk", "Короткий опис", "Повний опис", "<p>Повний опис</p>", "", "Опис для пошуку")])
                .ToLookup(text => text.ModelId),
            Documents = Array.Empty<PublicModelDocumentFacts>().ToLookup(document => document.ModelId)
        };
    }

    private static PublicProductFacts Product(int id, string name, ProductCategoryId categoryId, string photo,
        decimal? price, bool inStock = true, string? slug = null)
        => new(ProductId.Create(id), name, name, slug ?? $"product-{id}", categoryId, photo, price, inStock, false, false,
            id == 101 ? "Apecs" : "");
}
