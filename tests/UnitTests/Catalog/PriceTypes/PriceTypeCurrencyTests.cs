using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Domain.Monetary;
using Catalog.Domain.PriceTypes;
using UnitTests.BuildingBlocks.Results;

namespace UnitTests.Catalog.PriceTypes;

/// <summary>Spec sales/010 R-01, R-02: the price type owns its currency.</summary>
public sealed class PriceTypeCurrencyTests
{
    [Theory]
    [InlineData("*ОПТ $", "USD")]
    [InlineData("РОЗНИЦА $", "USD")]
    [InlineData("*ОПТ ГРН", "UAH")]
    [InlineData("****5 ЗАКУП", "UAH")]
    public void ANewTypeFromOneC_IsInDollarsOnlyWhenItsNameHasADollarSign(string name, string currency)
        => Assert.Equal(currency, PriceType.Create(PriceTypeId.Create(1), name).Currency.Value);

    [Fact]
    public void TheOneCSync_ChangesTheNameButNotTheCurrency()
    {
        var type = PriceType.Create(PriceTypeId.Create(7), "****5 ЗАКУП");
        DomainAssert.Succeeds(type.ChangeCurrency(CurrencyCode.Usd, isSiteRetailType: false));

        type.UpdateName("****5 ЗАКУП НОВИЙ");

        Assert.Equal(("****5 ЗАКУП НОВИЙ", CurrencyCode.Usd), (type.PriceTypeName, type.Currency));
    }

    [Fact]
    public void ChangeCurrency_TellsWhetherItChanged()
    {
        var type = PriceType.Create(PriceTypeId.Create(1), "*ОПТ");

        Assert.True(DomainAssert.Succeeds(type.ChangeCurrency(CurrencyCode.Usd, isSiteRetailType: false)));
        Assert.False(DomainAssert.Succeeds(type.ChangeCurrency(CurrencyCode.Usd, isSiteRetailType: false)));
        Assert.Equal(CurrencyCode.Usd, type.Currency);
    }

    [Fact]
    public void TheSiteRetailType_StaysInHryvnias()
    {
        var type = PriceType.Create(PriceTypeId.Create(11), "Розница халтмаг 30%");

        var error = DomainAssert.Fails(type.ChangeCurrency(CurrencyCode.Usd, isSiteRetailType: true));

        Assert.Equal(("Catalog.PriceType.RetailMustBeUah", global::BuildingBlocks.Domain.Abstractions.Errors.ErrorType.Conflict),
            (error.Code, error.Type));
        Assert.Equal(CurrencyCode.Uah, type.Currency);
    }
}
