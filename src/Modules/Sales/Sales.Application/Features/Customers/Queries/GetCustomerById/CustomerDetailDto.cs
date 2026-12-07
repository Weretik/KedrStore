namespace Sales.Application.Features.Customers.Queries.GetCustomerById;

/// <param name="DefaultPriceTypeCurrency">«UAH» or «USD» of the default price type (spec sales/010); null when Catalog does not know the type.</param>
public sealed record CustomerDetailDto(
    string CounterpartyId,
    string Name,
    string? Phone,
    string Email,
    int DefaultPriceTypeId,
    IReadOnlyList<CustomerCategoryPriceTypeDto> CategoryPriceTypes,
    string? DefaultPriceTypeName = null,
    string? DefaultPriceTypeCurrency = null);
