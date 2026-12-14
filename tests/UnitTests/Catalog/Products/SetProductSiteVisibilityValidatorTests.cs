using Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;
using Catalog.Contracts.Products.SiteVisibility;

namespace UnitTests.Catalog.Products;

/// <summary>Spec catalog/014 SV-01 input rules for <c>PUT /api/admin/products/{id}/site-visibility</c>.</summary>
public sealed class SetProductSiteVisibilityValidatorTests
{
    private readonly SetProductSiteVisibilityValidator _validator = new();

    [Theory]
    [InlineData("asOneC")]
    [InlineData("shown")]
    [InlineData("hidden")]
    public void AcceptsTheThreeValues(string value)
        => Assert.True(Validate(731, value).IsValid);

    [Theory]
    [InlineData(731, "Shown", "siteVisibility")]
    [InlineData(731, "", "siteVisibility")]
    [InlineData(0, "shown", "ProductId")]
    public void RejectsUnknownValuesAndIds(int productId, string value, string property)
    {
        var result = Validate(productId, value);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == property);
    }

    private FluentValidation.Results.ValidationResult Validate(int productId, string value)
        => _validator.Validate(new SetProductSiteVisibilityCommand(productId, new SetProductSiteVisibilityRequest(value)));
}
