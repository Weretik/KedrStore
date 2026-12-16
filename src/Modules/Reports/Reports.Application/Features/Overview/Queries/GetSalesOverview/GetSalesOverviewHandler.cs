using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Overview.Queries.GetSalesOverview;

/// <summary>
/// R-14: four grouped reads (month totals, products, buyers, codes of the names that appear) and
/// <see cref="OverviewCalculator"/>. Dollars only (owner 2026-12-16); a buyer «bought» in a month when it has any line.
/// </summary>
public sealed class GetSalesOverviewHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesOverviewQuery, Result<SalesOverviewDto>>
{
    public async ValueTask<Result<SalesOverviewDto>> Handle(GetSalesOverviewQuery query,
        CancellationToken cancellationToken)
    {
        var months = await StoredMonths.PickAsync(db, query.Month, cancellationToken);
        if (months is null)
            return Result<SalesOverviewDto>.NotFound("Цей місяць ще не завантажено.");

        var usd = CurrencyCode.Usd;
        var totals = await db.SalesLines.AsNoTracking()
            .GroupBy(line => line.Month)
            .Select(group => new MonthTotals(
                group.Key,
                group.Sum(line => line.Currency == usd ? line.Turnover : 0m),
                group.Select(line => line.BuyerKey).Distinct().Count(),
                group.Select(line => line.ProductKey).Distinct().Count(),
                group.Where(line => line.Currency == usd).Select(line => line.BuyerKey).Distinct().Count()))
            .ToListAsync(cancellationToken);

        var keyMonths = months.Usual.Select(period => period.Month).Append(months.Target.Month).ToList();
        if (months.LastYear is { } last)
            keyMonths.Add(last.Month);
        var lines = db.SalesLines.AsNoTracking().Where(line => keyMonths.Contains(line.Month));
        var products = await lines.Where(line => line.Currency == usd)
            .GroupBy(line => new { line.Month, line.ProductKey })
            .Select(group => new KeySum(group.Key.Month, group.Key.ProductKey, group.Max(line => line.ProductName)!,
                group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);
        var buyers = await lines
            .GroupBy(line => new { line.Month, line.BuyerKey })
            .Select(group => new KeySum(group.Key.Month, group.Key.BuyerKey, group.Max(line => line.BuyerName)!,
                group.Sum(line => line.Currency == usd ? line.Turnover : 0m)))
            .ToListAsync(cancellationToken);

        var productKeys = products.Select(sum => sum.Key).Distinct().ToArray();
        var buyerKeys = buyers.Select(sum => sum.Key).Distinct().ToArray();
        var links = await db.NameLinks.AsNoTracking()
            .Where(link => link.TargetCode != null
                && ((link.Kind == NameLinkKind.Product && productKeys.Contains(link.NameKey))
                    || (link.Kind == NameLinkKind.Buyer && buyerKeys.Contains(link.NameKey))))
            .Select(link => new { link.Kind, link.NameKey, link.TargetCode })
            .ToListAsync(cancellationToken);
        var productCodes = links.Where(link => link.Kind == NameLinkKind.Product)
            .ToDictionary(link => link.NameKey, link => link.TargetCode!);
        var buyerCodes = links.Where(link => link.Kind == NameLinkKind.Buyer)
            .ToDictionary(link => link.NameKey, link => link.TargetCode!);

        return Result.Success(OverviewCalculator.Build(months, query.Base, totals, products, buyers, productCodes,
            buyerCodes));
    }
}
