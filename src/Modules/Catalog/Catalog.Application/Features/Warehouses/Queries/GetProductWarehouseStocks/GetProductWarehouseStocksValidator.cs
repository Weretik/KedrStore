namespace Catalog.Application.Features.Warehouses.Queries.GetProductWarehouseStocks;

public sealed class GetProductWarehouseStocksValidator : AbstractValidator<GetProductWarehouseStocksQuery>
{
    public const int MaxProducts = 200;

    public GetProductWarehouseStocksValidator()
    {
        RuleFor(query => query.ProductIds).NotEmpty().WithMessage("Вкажіть хоча б один товар.");
        RuleFor(query => query.ProductIds.Count).LessThanOrEqualTo(MaxProducts)
            .OverridePropertyName(nameof(GetProductWarehouseStocksQuery.ProductIds))
            .WithMessage($"Не більше {MaxProducts} товарів за один запит.");
        RuleForEach(query => query.ProductIds).InclusiveBetween(1, ProductId.MaxValue)
            .WithMessage("Некоректний код товару.");
    }
}
