using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;

/// <summary>
/// Sets a price type's currency and re-stamps all its prices in one transaction (spec sales/010 R-02): the type's row
/// and a set-based update of its prices commit together, so no price is left in the old currency. The site's retail
/// type stays in hryvnias (409). Repeating the request with the same currency changes nothing.
/// </summary>
public sealed class SetPriceTypeCurrencyHandler(
    ICatalogRepository<PriceType> priceTypes,
    IReadCatalogDbContext db,
    ICatalogTransaction transaction,
    IOptions<CatalogPricingOptions> pricing,
    ILogger<SetPriceTypeCurrencyHandler> logger)
    : ICommandHandler<SetPriceTypeCurrencyCommand, Result<AdminPriceTypeDto>>
{
    public async ValueTask<Result<AdminPriceTypeDto>> Handle(SetPriceTypeCurrencyCommand command,
        CancellationToken cancellationToken)
    {
        var id = PriceTypeId.Create(command.PriceTypeId);
        var priceType = await priceTypes.GetByIdAsync(id, cancellationToken);
        if (priceType is null)
            return Result.NotFound();

        var currency = CurrencyCode.Create(command.Currency);
        if (currency.IsFailure)
            return currency.Error!.ToResult<AdminPriceTypeDto>();
        var changed = priceType.ChangeCurrency(currency.Value, id.Value == pricing.Value.RetailPriceTypeId);
        if (changed.IsFailure)
            return changed.Error!.ToResult<AdminPriceTypeDto>();

        var answer = new AdminPriceTypeDto(id.Value, priceType.PriceTypeName, priceType.Currency.Value);
        if (!changed.Value)
            return Result.Success(answer);

        return await transaction.RunAsync(async ct =>
        {
            await priceTypes.SaveChangesAsync(ct);
            var code = priceType.Currency.Value;
            var stamped = await db.ProductPrices
                .Where(price => price.PriceTypeId == id && price.CurrencyIso != code)
                .ExecuteUpdateAsync(set => set.SetProperty(price => price.CurrencyIso, code), ct);
            logger.LogInformation("Price type {PriceTypeId} is now in {Currency}; {Prices} prices re-stamped.",
                id.Value, code, stamped);
            return Result.Success(answer);
        }, cancellationToken);
    }
}
