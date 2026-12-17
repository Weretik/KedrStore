using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetYearOverYear;

/// <summary>
/// R-17: the stored months, one grouped read of dollars per product (or buyer) and month over the period and its base,
/// the codes of those names, then <see cref="YearOverYearCalculator"/>. Hryvnia lines are left out (owner 2026-12-16).
/// </summary>
public sealed class GetYearOverYearHandler(IReadReportsDbContext db)
    : IQueryHandler<GetYearOverYearQuery, Result<YearOverYearDto>>
{
    public async ValueTask<Result<YearOverYearDto>> Handle(GetYearOverYearQuery query,
        CancellationToken cancellationToken)
    {
        var period = await SalesPeriod.LoadAsync(db, query.From, query.To, cancellationToken);
        if (period is null)
            return Result<YearOverYearDto>.NotFound("За цей період ще нічого не завантажено.");

        var months = period.Months.Concat(period.BaseMonths).ToArray();
        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking().Where(line => line.Currency == usd && months.Contains(line.Month));
        var buyers = query.Subject == DeviationSubject.Buyers;
        var sums = await (buyers
                ? lines.Select(line => new { line.Month, Key = line.BuyerKey, Name = line.BuyerName, line.Turnover })
                : lines.Select(line => new { line.Month, Key = line.ProductKey, Name = line.ProductName, line.Turnover }))
            .GroupBy(line => new { line.Month, line.Key })
            .Select(group => new KeyMonthSum(group.Key.Month, group.Key.Key, group.Max(line => line.Name)!,
                group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);

        var codes = await InsightNames.CodesAsync(db, buyers ? NameLinkKind.Buyer : NameLinkKind.Product,
            sums.Select(sum => sum.Key).Distinct().ToList(), cancellationToken);
        return Result.Success(YearOverYearCalculator.Build(period, query, sums, codes));
    }
}
