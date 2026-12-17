namespace Reports.Application.Features.StockUploads.Queries.GetStockMonths;

/// <summary>Spec reports/003 S-5: every stored movement month, newest first, with its checks.</summary>
public sealed record GetStockMonthsQuery : IQuery<Result<IReadOnlyList<StockMonthDto>>>;
