using System.Globalization;
using BuildingBlocks.Domain.Abstractions.Errors;
using BuildingBlocks.Domain.Monetary;
using Sales.Domain.Orders.Pricing;

namespace Sales.Domain.Orders.Errors;

/// <summary>
/// Why a manager's order line cannot be priced. The codes are the order workspace's public error codes, and the admin
/// shows the messages as they are; amounts carry their own currency sign (spec sales/010 R-06).
/// </summary>
public static class OrderPricingErrors
{
    public static DomainError UnavailableProduct(string productName, decimal stock, int quantity) =>
        new("unavailable_product",
            $"Недостатньо товару «{productName}» на складі: доступно {stock}, потрібно {quantity}.");

    public static DomainError UnavailablePrice(string productName) =>
        new("unavailable_price", $"Для товару «{productName}» немає ціни для цього клієнта.");

    public static DomainError PriceBelowMinimum(string productName, Money basePrice, Money unitPrice)
    {
        var minimum = Money.Create(OrderLinePricing.MinDiscountedUnitPrice, basePrice.Currency).Value;
        return new("price_below_minimum", basePrice.Amount <= minimum.Amount
            ? $"Ціна «{productName}» {Text(basePrice)} — знижку застосувати не можна."
            : $"Ціна «{productName}» після знижки {Text(unitPrice)}, а має бути щонайменше {Text(minimum)} за шт. " +
              $"Найбільша знижка — {Text(Money.Create(basePrice.Amount - minimum.Amount, basePrice.Currency).Value)}.");
    }

    public static DomainError AmountOverflow() =>
        new("amount_overflow", "Сума замовлення завелика. Зменште кількість.");

    private static string Text(Money money)
        => money.Amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + money.Currency.Symbol;
}
