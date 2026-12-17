namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <summary>Every stored month, newest first, with its period, size and totals (spec reports/001 R-17).</summary>
public sealed record GetSalesMonthsQuery : IQuery<Result<IReadOnlyList<SalesMonthDto>>>;
