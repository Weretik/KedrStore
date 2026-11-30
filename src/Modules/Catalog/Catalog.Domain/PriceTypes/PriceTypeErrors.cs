using BuildingBlocks.Domain.Abstractions.Errors;

namespace Catalog.Domain.PriceTypes;

public static class PriceTypeErrors
{
    public static DomainError RetailMustBeUah(string priceTypeName) =>
        DomainError.Conflict("Catalog.PriceType.RetailMustBeUah",
            $"«{priceTypeName}» — роздрібний тип ціни сайту: сайт показує його ціни в гривнях, тому валюта лишається UAH.");

    public static DomainError FileNeedsUah(string priceTypeName) =>
        DomainError.Conflict("Catalog.PriceType.FileNeedsUah",
            $"Тип ціни «{priceTypeName}» у доларах, а файл цін приймає лише гривні. Поверніть йому валюту UAH.");
}
