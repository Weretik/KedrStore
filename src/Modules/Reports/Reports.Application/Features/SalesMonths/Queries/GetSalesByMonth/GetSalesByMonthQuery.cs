namespace Reports.Application.Features.SalesMonths.Queries.GetSalesByMonth;

/// <summary>
/// R-5: quantity and turnover by month of the products whose name has every word of <paramref name="Product"/>,
/// bought by the buyer with the key <paramref name="BuyerKey"/>; both optional. Products by total turnover.
/// </summary>
public sealed record GetSalesByMonthQuery(string? Product, string? BuyerKey, int Page = 1, int PageSize = 50)
    : IQuery<Result<SalesByMonthDto>>;
