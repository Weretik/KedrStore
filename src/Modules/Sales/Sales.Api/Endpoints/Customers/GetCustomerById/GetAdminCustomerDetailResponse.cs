namespace Sales.Api.Endpoints.Customers.GetCustomerById;

/// <param name="DefaultPriceTypeCurrency">«UAH» or «USD» (spec sales/010); null when the price type is unknown.</param>
public sealed record GetAdminCustomerDetailResponse(
    string CounterpartyId,
    string Name,
    string? Phone,
    string Email,
    int DefaultPriceTypeId,
    IReadOnlyList<GetAdminCustomerCategoryPriceTypeResponse> CategoryPriceTypes,
    string? DefaultPriceTypeName,
    string? DefaultPriceTypeCurrency);
