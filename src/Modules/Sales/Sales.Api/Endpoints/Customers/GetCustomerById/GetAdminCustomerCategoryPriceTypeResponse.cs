namespace Sales.Api.Endpoints.Customers.GetCustomerById;

/// <param name="PriceTypeCurrency">«UAH» or «USD» (spec sales/010); null when the price type is unknown.</param>
public sealed record GetAdminCustomerCategoryPriceTypeResponse(
    int CategoryId,
    int PriceTypeId,
    string? CategoryName,
    string? PriceTypeName,
    string? PriceTypeCurrency);
