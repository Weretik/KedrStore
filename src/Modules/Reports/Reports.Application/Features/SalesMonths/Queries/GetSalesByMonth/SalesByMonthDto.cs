namespace Reports.Application.Features.SalesMonths.Queries.GetSalesByMonth;

/// <summary>R-5: every stored month (oldest first) and a page of products with their sales in those months.</summary>
/// <param name="MonthTotals">R-11: every product the filters keep (not only the page), summed by month, for the chart.</param>
public sealed record SalesByMonthDto(
    IReadOnlyList<DateOnly> Months,
    IReadOnlyList<ProductSalesRowDto> Products,
    int Page,
    int PageSize,
    int TotalProducts,
    IReadOnlyList<MonthSalesDto> MonthTotals);

/// <param name="ProductCode">The 1C code of the linked Admin product, or null while the name has no link.</param>
/// <param name="Months">Only the months with sales.</param>
public sealed record ProductSalesRowDto(
    string ProductKey,
    string ProductName,
    string? ProductCode,
    IReadOnlyList<MonthSalesDto> Months,
    decimal TotalQuantity,
    IReadOnlyList<CurrencyAmountDto> TotalTurnover);

public sealed record MonthSalesDto(DateOnly Month, decimal Quantity, IReadOnlyList<CurrencyAmountDto> Turnover);

/// <summary>An amount in one currency, «UAH» or «USD»; amounts of different currencies are never added.</summary>
public sealed record CurrencyAmountDto(string Currency, decimal Amount);
