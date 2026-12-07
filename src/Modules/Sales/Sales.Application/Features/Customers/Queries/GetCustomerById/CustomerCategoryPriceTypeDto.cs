namespace Sales.Application.Features.Customers.Queries.GetCustomerById;

/// <param name="PriceTypeCurrency">«UAH» or «USD» of the price type (spec sales/010); null when Catalog does not know the type.</param>
public sealed record CustomerCategoryPriceTypeDto(
    int CategoryId,
    int PriceTypeId,
    string? CategoryName = null,
    string? PriceTypeName = null,
    string? PriceTypeCurrency = null);
