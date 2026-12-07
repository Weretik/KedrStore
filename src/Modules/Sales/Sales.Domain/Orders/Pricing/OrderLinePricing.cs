using BuildingBlocks.Domain.Monetary;
using Sales.Domain.Orders.Errors;

namespace Sales.Domain.Orders.Pricing;

/// <summary>
/// The price of one order line a manager builds: the product must be in stock and have the customer's price, in the
/// currency of its price type (spec sales/010 R-06); the manager's adjustment is in that currency, a discount may not
/// take a unit below 1 unit of it (a product already cheaper keeps its price), and the amount must fit.
/// </summary>
public static class OrderLinePricing
{
    /// <summary>Largest per-unit discount or markup, in the line's currency, a manager may enter.</summary>
    public const decimal MaxPriceAdjustment = 1_000_000m;

    /// <summary>Lowest unit price, in the line's currency (1 ₴ or 1 $), a discount may bring a product to.</summary>
    public const decimal MinDiscountedUnitPrice = 1m;

    public static DomainResult<PricedLine> Price(
        string productName, decimal stock, Money? basePrice, int quantity, decimal priceAdjustment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        ArgumentOutOfRangeException.ThrowIfLessThan(quantity, 1);

        if (stock < quantity)
            return OrderPricingErrors.UnavailableProduct(productName, stock, quantity);
        if (basePrice is not { } price)
            return OrderPricingErrors.UnavailablePrice(productName);
        var adjustment = Money.Create(priceAdjustment, price.Currency);
        if (adjustment.IsFailure)
            return adjustment.Error!;
        var unitPrice = price.Add(adjustment.Value);
        if (unitPrice.IsFailure)
            return OrderPricingErrors.AmountOverflow();
        if (priceAdjustment < 0m && unitPrice.Value.Amount < Math.Min(MinDiscountedUnitPrice, price.Amount))
            return OrderPricingErrors.PriceBelowMinimum(productName, price, unitPrice.Value);
        var lineAmount = unitPrice.Value.Multiply(quantity);
        return lineAmount.IsFailure
            ? OrderPricingErrors.AmountOverflow()
            : new PricedLine(price, unitPrice.Value, lineAmount.Value);
    }

    /// <summary>The totals per currency, never added across currencies, or an error when one does not fit.</summary>
    public static DomainResult<MoneyTotals> Totals(IEnumerable<Money> lineAmounts)
    {
        ArgumentNullException.ThrowIfNull(lineAmounts);
        var totals = MoneyTotals.Sum(lineAmounts);
        return totals.IsFailure ? OrderPricingErrors.AmountOverflow() : totals;
    }
}

/// <param name="BaseUnitPrice">The customer's price for one unit before the manager's adjustment.</param>
/// <param name="UnitPrice">The price for one unit after the adjustment.</param>
public sealed record PricedLine(Money BaseUnitPrice, Money UnitPrice, Money LineAmount);
