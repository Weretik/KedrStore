using BuildingBlocks.Domain.Abstractions.Errors;

namespace Catalog.Domain.Products.Prices;

public static class ProductPriceErrors
{
    public static DomainError ProductIdRequired() =>
        new("Catalog.ProductPrice.ProductId.Required", "Потрібен код товару.", Field: "ProductId");

    public static DomainError PriceTypeRequired() =>
        new("Catalog.ProductPrice.PriceType.Required", "Оберіть тип ціни.", Field: "PriceTypeId");

    public static DomainError AmountNegative() =>
        new("Catalog.ProductPrice.Amount.Negative", "Ціна не може бути від'ємною.", Field: "Amount");

    public static DomainError AmountOutOfRange() =>
        new("Catalog.ProductPrice.Amount.OutOfRange", $"Ціна має бути від 0 до {ProductPrice.MaximumAmount:0}.",
            Field: "Amount");

    public static DomainError LockedFromOneC() =>
        DomainError.Conflict("Catalog.ProductPrice.LockedFromOneC",
            "Ціну завантажено з файлу, тому 1С її не змінює.");
}
