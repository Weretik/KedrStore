namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

public sealed class GetSalesMonthsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesMonthsQuery, Result<IReadOnlyList<SalesMonthDto>>>
{
    public async ValueTask<Result<IReadOnlyList<SalesMonthDto>>> Handle(GetSalesMonthsQuery query,
        CancellationToken cancellationToken)
    {
        var months = await db.SalesMonths.AsNoTracking()
            .OrderByDescending(month => month.Month)
            .Select(month => new
            {
                month.Month,
                month.PeriodFrom,
                month.PeriodTo,
                month.SourceName,
                UploadedAt = month.UpdatedAt ?? month.CreatedAt,
            })
            .ToListAsync(cancellationToken);
        var lines = await db.SalesLines.AsNoTracking()
            .GroupBy(line => line.Month)
            .Select(group => new { Month = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Month, row => row.Count, cancellationToken);

        return Result.Success<IReadOnlyList<SalesMonthDto>>(months
            .Select(month => new SalesMonthDto(
                month.Month, month.PeriodFrom, month.PeriodTo,
                ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo).IsWholeMonth,
                month.SourceName, month.UploadedAt, lines.GetValueOrDefault(month.Month)))
            .ToList());
    }
}
