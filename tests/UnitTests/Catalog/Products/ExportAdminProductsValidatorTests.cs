using Catalog.Application.Features.Products.Queries.ExportAdminProducts;

namespace UnitTests.Catalog.Products;

/// <summary>Spec catalog/015 input rules for <c>GET /api/admin/products/export</c>.</summary>
public sealed class ExportAdminProductsValidatorTests
{
    private readonly ExportAdminProductsValidator _validator = new();

    [Fact]
    public void AcceptsNoCategoryAndSeveral()
    {
        Assert.True(_validator.Validate(new ExportAdminProductsQuery([])).IsValid);
        Assert.True(_validator.Validate(new ExportAdminProductsQuery([10, 800_000_001])).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RejectsAWrongCategoryId_SC04(int categoryId)
        => Assert.False(_validator.Validate(new ExportAdminProductsQuery([10, categoryId])).IsValid);

    [Fact]
    public void RejectsTooManyCategories()
        => Assert.False(_validator.Validate(new ExportAdminProductsQuery([.. Enumerable.Range(1, 501)])).IsValid);
}
