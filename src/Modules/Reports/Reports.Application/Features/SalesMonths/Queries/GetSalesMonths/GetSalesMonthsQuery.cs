namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <summary>Every stored month, newest first, with its period and size.</summary>
public sealed record GetSalesMonthsQuery : IQuery<Result<IReadOnlyList<SalesMonthDto>>>;
