namespace Reports.Application.Features.StockAnalysis.Queries.GetStockGroups;

/// <summary>Spec reports/003 S-22: the groups of the movement report for the list filters.</summary>
public sealed record GetStockGroupsQuery : IQuery<Result<IReadOnlyList<StockGroupDto>>>;

/// <param name="Products">Codes whose newest movement row is in the group.</param>
public sealed record StockGroupDto(string Group, int Products);
