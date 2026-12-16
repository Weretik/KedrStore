namespace Reports.Application.Features.SalesMonths.Queries.GetSalesBuyers;

/// <summary>Buyers of the stored reports whose name has every word of <paramref name="Search"/>, for the R-5 filter.</summary>
public sealed record GetSalesBuyersQuery(string? Search, int Limit = 30) : IQuery<Result<IReadOnlyList<SalesBuyerDto>>>;

/// <param name="Key">What the by-month report takes as its buyer filter.</param>
public sealed record SalesBuyerDto(string Key, string Name);
