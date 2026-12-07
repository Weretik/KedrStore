using BuildingBlocks.Domain.Monetary;

namespace Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;

public sealed class SetPriceTypeCurrencyValidator : AbstractValidator<SetPriceTypeCurrencyCommand>
{
    public SetPriceTypeCurrencyValidator()
    {
        RuleFor(command => command.PriceTypeId).InclusiveBetween(1, PriceTypeId.MaxValue)
            .WithMessage("Оберіть тип ціни.");
        RuleFor(command => command.Currency)
            .Must(currency => CurrencyCode.Create(currency).IsSuccess)
            .WithMessage("Валюта типу ціни — UAH або USD.");
    }
}
