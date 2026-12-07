using Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;

namespace UnitTests.Catalog.PriceTypes;

/// <summary>Spec sales/010 SC-02: the currency is UAH or USD.</summary>
public sealed class SetPriceTypeCurrencyValidatorTests
{
    private readonly SetPriceTypeCurrencyValidator _validator = new();

    [Theory]
    [InlineData("UAH")]
    [InlineData("usd")]
    public void AcceptsASupportedCurrency(string currency)
        => Assert.True(_validator.Validate(new SetPriceTypeCurrencyCommand(1, currency)).IsValid);

    [Theory]
    [InlineData(0, "UAH")]
    [InlineData(1, "EUR")]
    [InlineData(1, "")]
    [InlineData(1, null)]
    public void RefusesAnUnknownTypeOrCurrency(int priceTypeId, string? currency)
        => Assert.False(_validator.Validate(new SetPriceTypeCurrencyCommand(priceTypeId, currency!)).IsValid);
}
