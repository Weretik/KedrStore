namespace Catalog.Application.Features.Products.Queries.GetAdminProductPrices;

public sealed class GetAdminProductPricesValidator : AbstractValidator<GetAdminProductPricesQuery>
{
    public GetAdminProductPricesValidator() =>
        RuleFor(query => query.ProductId).InclusiveBetween(1, ProductId.MaxValue).WithMessage("Некоректний код товару.");
}
