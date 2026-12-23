namespace Catalog.Application.Features.Products.Queries.ExportAdminProducts;

public sealed class ExportAdminProductsValidator : AbstractValidator<ExportAdminProductsQuery>
{
    private const int MaxCategories = 500;

    public ExportAdminProductsValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(query => query.CategoryIds)
            .NotNull()
            .WithMessage("Некоректний список категорій.")
            .Must(ids => ids.Count <= MaxCategories)
            .WithMessage($"Категорій — не більше {MaxCategories}.")
            .Must(ids => ids.All(id => id > 0))
            .WithMessage("Некоректна категорія.")
            .OverridePropertyName("categoryIds");
    }
}
