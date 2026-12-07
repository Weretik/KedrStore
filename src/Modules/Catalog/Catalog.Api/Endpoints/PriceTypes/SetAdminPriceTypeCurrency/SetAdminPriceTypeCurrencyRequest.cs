namespace Catalog.Api.Endpoints.PriceTypes.SetAdminPriceTypeCurrency;

/// <param name="Currency">«UAH» or «USD».</param>
public sealed record SetAdminPriceTypeCurrencyRequest(string Currency);
