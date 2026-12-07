using BuildingBlocks.Domain.Monetary;
using Sales.Domain.Orders.Pricing;

namespace UnitTests.Sales.Domain;

public sealed class OrderLinePricingTests
{
    [Fact]
    public void Price_AppliesTheAdjustmentToEachUnit()
    {
        var line = OrderLinePricing.Price("Ручка", stock: 10, basePrice: Uah(200m), quantity: 2, priceAdjustment: -50m).Value;

        Assert.Equal(new PricedLine(Uah(200m), Uah(150m), Uah(300m)), line);
    }

    [Fact]
    public void Price_KeepsTheCurrencyOfThePrice()
    {
        var line = OrderLinePricing.Price("Ручка", 10, Usd(12.5m), 2, 0.5m).Value;

        Assert.Equal(new PricedLine(Usd(12.5m), Usd(13m), Usd(26m)), line);
    }

    [Theory]
    [InlineData(1, 2, "unavailable_product")]
    [InlineData(5, 1, null)]
    public void Price_NeedsEnoughStock(decimal stock, int quantity, string? code)
        => Assert.Equal(code, OrderLinePricing.Price("Ручка", stock, Uah(10m), quantity, 0m).Error?.Code);

    [Fact]
    public void Price_NeedsTheCustomersPrice()
        => Assert.Equal("unavailable_price", OrderLinePricing.Price("Ручка", 5, null, 1, 0m).Error?.Code);

    [Theory]
    [InlineData(200, -199, null)]
    [InlineData(200, -199.01, "price_below_minimum")]
    [InlineData(0.5, -0.01, "price_below_minimum")]
    [InlineData(0.5, 0, null)]
    public void Price_KeepsADiscountedUnitAtOneHryvnia(double basePrice, double adjustment, string? code)
        => Assert.Equal(code,
            OrderLinePricing.Price("Ручка", 5, Uah((decimal)basePrice), 1, (decimal)adjustment).Error?.Code);

    [Fact]
    public void Price_KeepsADiscountedUnitAtOneDollar_AndSaysDollars()
    {
        var error = OrderLinePricing.Price("Ручка", 5, Usd(10m), 1, -9.5m).Error!;

        Assert.Equal("price_below_minimum", error.Code);
        Assert.Contains("1.00 $", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("₴", error.Message, StringComparison.Ordinal);
        Assert.True(OrderLinePricing.Price("Ручка", 5, Usd(10m), 1, -9m).IsSuccess);
    }

    [Fact]
    public void Price_RejectsAnAmountThatDoesNotFit()
        => Assert.Equal("amount_overflow",
            OrderLinePricing.Price("Ручка", int.MaxValue, Uah(decimal.MaxValue / 2), 3, 0m).Error?.Code);

    [Fact]
    public void Totals_KeepOneTotalPerCurrency()
        => Assert.Equal([Uah(3m), Usd(2m)], OrderLinePricing.Totals([Usd(2m), Uah(1m), Uah(2m)]).Value.Amounts);

    [Fact]
    public void Totals_RejectASumThatDoesNotFit()
        => Assert.Equal("amount_overflow",
            OrderLinePricing.Totals([Uah(decimal.MaxValue), Uah(1m)]).Error?.Code);

    private static Money Uah(decimal amount) => Money.Create(amount, CurrencyCode.Uah).Value;

    private static Money Usd(decimal amount) => Money.Create(amount, CurrencyCode.Usd).Value;
}
