using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.Products.Queries.GetAdminProductPrices;

public sealed class GetAdminProductPricesHandler(IReadCatalogDbContext db, IOptions<CatalogPricingOptions> pricing)
    : IQueryHandler<GetAdminProductPricesQuery, Result<IReadOnlyList<AdminProductPriceDto>>>
{
    public async ValueTask<Result<IReadOnlyList<AdminProductPriceDto>>> Handle(GetAdminProductPricesQuery query,
        CancellationToken cancellationToken)
    {
        var productId = ProductId.Create(query.ProductId);
        if (!await db.Products.AsNoTracking().AnyAsync(product => product.Id == productId, cancellationToken))
            return Result.NotFound();

        var rows = await (
                from price in db.ProductPrices.AsNoTracking()
                join type in db.PriceTypes.AsNoTracking() on price.PriceTypeId equals type.Id
                where price.ProductId == productId
                orderby type.Id
                select new { type.Id, type.PriceTypeName, price.Amount, price.CurrencyIso })
            .ToListAsync(cancellationToken);

        var options = pricing.Value;
        return Result.Success<IReadOnlyList<AdminProductPriceDto>>(rows
            .Where(row => query.IncludePurchasePrices || row.Id.Value != options.PurchasePriceTypeId)
            .Select(row => new AdminProductPriceDto(row.Id.Value, row.PriceTypeName, row.Amount, row.CurrencyIso,
                row.Id.Value == options.RetailPriceTypeId))
            .ToArray());
    }
}
