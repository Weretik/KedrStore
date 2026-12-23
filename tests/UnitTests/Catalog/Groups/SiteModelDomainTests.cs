using BuildingBlocks.Domain.Identifiers;
using UnitTests.BuildingBlocks.Results;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Texts;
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

namespace UnitTests.Catalog.Groups;

/// <summary>Spec catalog/007: a model's status and its texts.</summary>
public sealed class SiteModelDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 5, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Accept_PinsTheProposal_AndDropsItsKey_Once()
    {
        var model = ProductGroup.CreateAutomatic(ProductCategoryId.Create(10), "Ручка", "ручка", "ruchka", Now).Value;
        Assert.Equal(ProductGroupStatus.Proposed, model.Status);

        Assert.True(model.Accept("manager@example.com", Now));

        Assert.Equal(ProductGroupStatus.Accepted, model.Status);
        Assert.Null(model.GroupKey);
        Assert.Equal(("manager@example.com", Now), (model.AcceptedBy, model.AcceptedAt));
        Assert.False(model.Accept("admin@example.com", Now.AddHours(1)));
        Assert.Equal("manager@example.com", model.AcceptedBy);
    }

    [Fact]
    public void ManualModel_IsAcceptedAtOnce()
    {
        var model = ProductGroup.CreateManual(ProductCategoryId.Create(10), "Ручка KEDR", "ruchka-kedr", Now).Value;

        Assert.True(model.IsAccepted);
    }

    [Fact]
    public void ChangeCategory_MovesTheModel_AndTheSameCategoryChangesNothing_R22()
    {
        var model = ProductGroup.CreateManual(ProductCategoryId.Create(10), "Ручка KEDR", "ruchka-kedr", Now).Value;
        var later = Now.AddHours(1);

        Assert.False(model.ChangeCategory(ProductCategoryId.Create(10), later));
        Assert.Equal(Now, model.UpdatedAt);

        Assert.True(model.ChangeCategory(ProductCategoryId.Create(12), later));
        Assert.Equal((ProductCategoryId.Create(12), later), (model.CategoryId, model.UpdatedAt));
    }

    [Fact]
    public void Texts_AreTrimmed_CompleteWithShortAndSeoDescription_AndLimited()
    {
        var text = ProductGroupText.Create(ProductGroupId.Create(1), "uk", Now);
        Assert.False(text.IsComplete);

        Assert.True(text.Update("  Ручка ", ProductGroupDescription.Empty, "", "Опис для пошуку", Now).Value);
        Assert.Equal(("Ручка", string.Empty), (text.ShortDescription, text.Description));
        Assert.True(text.IsComplete);
        Assert.False(text.Update("Ручка", ProductGroupDescription.Create(" ", null).Value, null, "Опис для пошуку", Now)
            .Value);

        DomainAssert.Fails(text.Update(new string('x', 501), ProductGroupDescription.Empty, null, null, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductGroupText.Create(ProductGroupId.Create(1), "en", Now));
    }

    [Fact]
    public void Description_KeepsHtmlWithItsPlainText_AndChangesWhenOnlyTheFormattingDoes()
    {
        var text = ProductGroupText.Create(ProductGroupId.Create(1), "uk", Now);
        Assert.True(text.Update(null, ProductGroupDescription.Create("<p>Ручка</p>", "Ручка").Value, null, null, Now).Value);
        Assert.Equal(("<p>Ручка</p>", "Ручка"), (text.DescriptionHtml, text.Description));

        Assert.True(text.Update(null, ProductGroupDescription.Create("<h2>Ручка</h2>", "Ручка").Value, null, null, Now)
            .Value);
        Assert.Equal("<h2>Ручка</h2>", text.DescriptionHtml);
        DomainAssert.Fails(ProductGroupDescription.Create(new string('x', ProductGroupDescription.MaxLength + 1), "x"));
    }
}
