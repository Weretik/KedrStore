using BuildingBlocks.Domain.Abstractions.Errors;

namespace BuildingBlocks.Domain.Monetary;

/// <summary>Why an amount of money cannot be made or combined.</summary>
public static class MoneyErrors
{
    public static DomainError CurrencyRequired() =>
        new("Money.Currency.Required", "Вкажіть валюту: UAH або USD.", Field: "Currency");

    public static DomainError CurrencyNotSupported(string code) =>
        new("Money.Currency.NotSupported", $"Валюта {code} не підтримується: лише UAH або USD.", Field: "Currency");

    public static DomainError CurrencyMismatch(CurrencyCode left, CurrencyCode right) =>
        new("Money.Currency.Mismatch", $"Не можна додати суми в різних валютах: {left} і {right}.");

    public static DomainError Overflow() =>
        new("Money.Overflow", "Сума завелика.");
}
