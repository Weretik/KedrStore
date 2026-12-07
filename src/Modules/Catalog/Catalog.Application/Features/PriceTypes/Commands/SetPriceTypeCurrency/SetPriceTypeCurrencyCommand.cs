using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;

/// <summary>Staff set a price type's currency; its prices follow in the same transaction (spec sales/010 R-02).</summary>
public sealed record SetPriceTypeCurrencyCommand(int PriceTypeId, string Currency) : ICommand<Result<AdminPriceTypeDto>>;
