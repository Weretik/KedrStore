using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

/// <summary>
/// Spec reports/002 R-19: the stored months (one short read), the dollars per key and month of the period and its base
/// (one grouped read), the codes of those names (one read), then <see cref="AbcCalculator"/>. Hryvnia lines are left out.
/// </summary>
public sealed class GetSalesAbcHandler(IReadReportsDbContext db) : IQueryHandler<GetSalesAbcQuery, Result<AbcDto>>
{
    public async ValueTask<Result<AbcDto>> Handle(GetSalesAbcQuery query, CancellationToken cancellationToken)
    {
        var stored = (await db.SalesMonths.AsNoTracking()
                .Select(month => new { month.PeriodFrom, month.PeriodTo })
                .ToListAsync(cancellationToken))
            .Select(month => ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo))
            .ToList();
        var period = AbcPeriod.Pick(query.From, query.To, stored);
        if (period is null)
            return Result<AbcDto>.NotFound("За цей період ще нічого не завантажено.");

        var months = period.Months.Concat(period.BaseMonths).ToList();
        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking()
            .Where(line => line.Currency == usd && months.Contains(line.Month));
        var buyers = query.Subject == DeviationSubject.Buyers;
        var sums = buyers
            ? await lines.GroupBy(line => new { line.Month, line.BuyerKey })
                .Select(group => new AbcSum(group.Key.Month, group.Key.BuyerKey, group.Max(line => line.BuyerName)!,
                    group.Sum(line => line.Turnover)))
                .ToListAsync(cancellationToken)
            : await lines.GroupBy(line => new { line.Month, line.ProductKey })
                .Select(group => new AbcSum(group.Key.Month, group.Key.ProductKey, group.Max(line => line.ProductName)!,
                    group.Sum(line => line.Turnover)))
                .ToListAsync(cancellationToken);

        // TODO(merge): replace with the Insights/Shared names helper (I-3).
        var kind = buyers ? NameLinkKind.Buyer : NameLinkKind.Product;
        var keys = sums.Select(sum => sum.Key).Distinct().ToArray();
        var codes = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && link.TargetCode != null && keys.Contains(link.NameKey))
            .Select(link => new { link.NameKey, link.TargetCode })
            .ToDictionaryAsync(link => link.NameKey, link => link.TargetCode!, cancellationToken);

        return Result.Success(AbcCalculator.Build(period, query.Subject, query.Class, query.Search, query.Page,
            query.PageSize, sums, codes));
    }
}
