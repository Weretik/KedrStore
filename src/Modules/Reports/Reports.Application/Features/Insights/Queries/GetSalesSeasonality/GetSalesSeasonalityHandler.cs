namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

/// <summary>
/// Spec reports/002 R-20: the stored months (one short read), the dollars per product and whole stored month (one
/// grouped read), the codes of those products (one read), then <see cref="SeasonalityCalculator"/>.
/// </summary>
public sealed class GetSalesSeasonalityHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesSeasonalityQuery, Result<SeasonalityDto>>
{
    public async ValueTask<Result<SeasonalityDto>> Handle(GetSalesSeasonalityQuery query,
        CancellationToken cancellationToken)
    {
        var stored = (await db.SalesMonths.AsNoTracking()
                .Select(month => new { month.PeriodFrom, month.PeriodTo })
                .ToListAsync(cancellationToken))
            .Select(month => ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo))
            .ToList();
        var whole = stored.Where(period => period.IsWholeMonth).Select(period => period.Month).ToList();
        if (whole.Count < SeasonalityCalculator.MinWholeMonths)
            return Result.Success(SeasonalityCalculator.Build(stored, [], new Dictionary<string, string>(),
                query.OnlySeasonal, query.Search, query.Page, query.PageSize));

        var usd = CurrencyCode.Usd;
        var sums = await db.SalesLines.AsNoTracking()
            .Where(line => line.Currency == usd && whole.Contains(line.Month))
            .GroupBy(line => new { line.Month, line.ProductKey })
            .Select(group => new SeasonalSum(group.Key.Month, group.Key.ProductKey, group.Max(line => line.ProductName)!,
                group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);

        // TODO(merge): replace with the Insights/Shared names helper (I-3).
        var keys = sums.Select(sum => sum.Key).Distinct().ToArray();
        var codes = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == NameLinkKind.Product && link.TargetCode != null && keys.Contains(link.NameKey))
            .Select(link => new { link.NameKey, link.TargetCode })
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode!, cancellationToken);

        return Result.Success(SeasonalityCalculator.Build(stored, sums, codes, query.OnlySeasonal, query.Search,
            query.Page, query.PageSize));
    }
}
