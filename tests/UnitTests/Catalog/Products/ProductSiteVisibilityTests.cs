using BuildingBlocks.Domain.Identifiers;
using Catalog.Domain.Categories;
using Catalog.Domain.Products;

namespace UnitTests.Catalog.Products;

/// <summary>Spec catalog/014: a manual «show on site» choice wins over the 1C flag.</summary>
public sealed class ProductSiteVisibilityTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = Created.AddDays(1);

    [Fact]
    public void Create_FollowsOneC_SV02()
    {
        var product = NewProduct(exportToSite: true);

        Assert.Equal(ProductSiteVisibility.AsOneC, product.SiteVisibility);
        Assert.True(product.ExportToSiteOneC);
        Assert.True(product.ExportToSite);
    }

    [Fact]
    public void Shown_PutsTheProductOnTheSite_WhenOneCSaysNo_SC01()
    {
        var product = NewProduct(exportToSite: false);

        var changed = product.SetSiteVisibility(ProductSiteVisibility.Shown, Later);

        Assert.True(changed.Value);
        Assert.True(product.ExportToSite);
        Assert.False(product.ExportToSiteOneC);
        Assert.Equal(Later, product.UpdatedAt);
    }

    [Fact]
    public void AsOneC_BringsThe1CValueBack_SC01()
    {
        var product = NewProduct(exportToSite: false);
        product.SetSiteVisibility(ProductSiteVisibility.Shown, Later);

        product.SetSiteVisibility(ProductSiteVisibility.AsOneC, Later);

        Assert.False(product.ExportToSite);
        Assert.Equal(ProductSiteVisibility.AsOneC, product.SiteVisibility);
    }

    [Fact]
    public void Hidden_TakesTheProductOffTheSite_WhenOneCSaysYes_SC02()
    {
        var product = NewProduct(exportToSite: true);

        product.SetSiteVisibility(ProductSiteVisibility.Hidden, Later);

        Assert.False(product.ExportToSite);
        Assert.True(product.ExportToSiteOneC);
    }

    [Fact]
    public void OneCSync_KeepsTheManualChoice_AndRemembersThe1CValue_SC03()
    {
        var product = NewProduct(exportToSite: false);
        product.SetSiteVisibility(ProductSiteVisibility.Hidden, Later);

        var changed = product.UpdateFromOneC("Замок", ProductCategoryId.Create(10), 1, true, false, false, Later);

        Assert.True(changed.Value);
        Assert.Equal(ProductSiteVisibility.Hidden, product.SiteVisibility);
        Assert.True(product.ExportToSiteOneC);
        Assert.False(product.ExportToSite);
    }

    [Fact]
    public void OneCSync_ChangesTheResult_WhileFollowing1C_SV03()
    {
        var product = NewProduct(exportToSite: false);

        product.UpdateFromOneC("Замок", ProductCategoryId.Create(10), 1, true, false, false, Later);

        Assert.True(product.ExportToSite);
    }

    [Fact]
    public void OneCSync_PutsAWrongResultRight_AF01()
    {
        var product = NewProduct(exportToSite: true);
        product.SetSiteVisibility(ProductSiteVisibility.Hidden, Later);
        // A sync that loaded the product before the admin's change saved the old result over it.
        typeof(Product).GetProperty(nameof(Product.ExportToSite))!.SetValue(product, true);

        var changed = product.UpdateFromOneC("Замок", ProductCategoryId.Create(10), 1, true, false, false, Later);

        Assert.True(changed.Value);
        Assert.False(product.ExportToSite);
    }

    [Fact]
    public void SameChoiceAgain_ChangesNothing_SC04()
    {
        var product = NewProduct(exportToSite: true);

        var changed = product.SetSiteVisibility(ProductSiteVisibility.AsOneC, Later);

        Assert.False(changed.Value);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void UnknownValue_IsRefused_SV01()
    {
        var product = NewProduct(exportToSite: true);

        var changed = product.SetSiteVisibility((ProductSiteVisibility)9, Later);

        Assert.True(changed.IsFailure);
        Assert.Equal(ProductSiteVisibility.AsOneC, product.SiteVisibility);
    }

    private static Product NewProduct(bool exportToSite)
        => Product.Create(ProductId.Create(1), "R", "Замок", "zamok", ProductCategoryId.Create(10),
            Created, 0, 1, false, false, exportToSite).Value;
}
