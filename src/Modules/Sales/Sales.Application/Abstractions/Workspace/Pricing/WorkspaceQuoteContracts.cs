namespace Sales.Application.Abstractions.Workspace.Pricing;

public sealed record WorkspaceQuoteRequest(string CounterpartyId, IReadOnlyList<WorkspaceInputLine> Lines);
/// <param name="BaseUnitPrice">The customer's price for one unit before the manager's adjustment.</param>
/// <param name="UnitPrice">The final price for one unit: <paramref name="BaseUnitPrice"/> plus <paramref name="PriceAdjustment"/>.</param>
/// <param name="Currency">«UAH» or «USD»: the currency of the line's price type; every amount of the line is in it (spec sales/010).</param>
/// <param name="PriceTypeId">The customer's price type that priced the line (spec sales/010 R-13).</param>
/// <param name="PriceTypeName">That price type's name; null while 1C has not sent the type.</param>
/// <param name="PriceTypeRuleCategoryId">The category of the customer's rule that chose the type; null for the default type.</param>
public sealed record WorkspaceQuoteLine(string ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal LineAmount,
    decimal BaseUnitPrice, decimal PriceAdjustment, string Currency, int PriceTypeId, string? PriceTypeName,
    int? PriceTypeRuleCategoryId);
/// <param name="TotalAmount">Legacy for the mobile app: the total of the hryvnia lines only. Use <paramref name="Totals"/>.</param>
/// <param name="Totals">One total per currency present, hryvnias first; currencies are never added (spec sales/010 R-08).</param>
public sealed record WorkspaceQuote(string CounterpartyId, IReadOnlyList<WorkspaceQuoteLine> Lines, decimal TotalAmount, string QuoteFingerprint,
    IReadOnlyList<WorkspaceCurrencyTotal> Totals);
/// <param name="AdjustmentAmount">Sum of the manager's discounts (negative) and markups (positive) across all units in this currency.</param>
public sealed record WorkspaceCurrencyTotal(string Currency, decimal Amount, decimal AdjustmentAmount);
public sealed record WorkspaceOrderConflict(string Code, WorkspaceQuote? Quote);

public sealed record WorkspaceCustomerPricesRequest(string CounterpartyId, IReadOnlyList<string> ProductIds);
/// <param name="UnitPrice">The customer's price for one unit, or null when the product has no such price.</param>
/// <param name="Currency">«UAH» or «USD»: the currency of the price type that applies; null for an unknown product.</param>
/// <param name="PriceTypeId">The customer's price type for the product, also when it has no price; null for an unknown product (spec sales/010 R-13).</param>
/// <param name="PriceTypeName">That price type's name; null while 1C has not sent the type.</param>
/// <param name="PriceTypeRuleCategoryId">The category of the customer's rule that chose the type; null for the default type.</param>
public sealed record WorkspaceCustomerPrice(string ProductId, decimal? UnitPrice, string? Currency, int? PriceTypeId,
    string? PriceTypeName, int? PriceTypeRuleCategoryId);
public sealed record WorkspaceCustomerPrices(string CounterpartyId, IReadOnlyList<WorkspaceCustomerPrice> Prices);
