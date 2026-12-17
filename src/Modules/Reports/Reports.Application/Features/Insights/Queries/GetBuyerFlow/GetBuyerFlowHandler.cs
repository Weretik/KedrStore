using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerFlow;

/// <summary>
/// R-18: the stored months, one grouped read of dollars per buyer and month over every stored month, the buyers'
/// codes, then one grouped read per product and month for the page's buyers only (their top product), and
/// <see cref="BuyerFlowCalculator"/>. Hryvnia lines are left out (owner 2026-12-16).
/// </summary>
public sealed class GetBuyerFlowHandler(IReadReportsDbContext db)
    : IQueryHandler<GetBuyerFlowQuery, Result<BuyerFlowDto>>
{
    public async ValueTask<Result<BuyerFlowDto>> Handle(GetBuyerFlowQuery query, CancellationToken cancellationToken)
    {
        var period = await SalesPeriod.LoadAsync(db, query.From, query.To, cancellationToken);
        if (period is null)
            return Result<BuyerFlowDto>.NotFound("За цей період ще нічого не завантажено.");

        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking().Where(line => line.Currency == usd);
        var buyers = await lines
            .GroupBy(line => new { line.Month, line.BuyerKey })
            .Select(group => new KeyMonthSum(group.Key.Month, group.Key.BuyerKey, group.Max(line => line.BuyerName)!,
                group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);
        var codes = await InsightNames.CodesAsync(db, NameLinkKind.Buyer,
            buyers.Select(sum => sum.Key).Distinct().ToList(), cancellationToken);

        var windows = BuyerFlowCalculator.PageWindows(period, query, buyers, codes);
        IReadOnlyList<BuyerProductSum> products = [];
        if (windows.Count > 0)
        {
            var keys = windows.Select(window => window.Key).ToArray();
            var from = windows.Min(window => window.From);
            var to = windows.Max(window => window.To);
            products = await lines
                .Where(line => keys.Contains(line.BuyerKey) && line.Month >= from && line.Month <= to)
                .GroupBy(line => new { line.BuyerKey, line.ProductKey, line.Month })
                .Select(group => new BuyerProductSum(group.Key.BuyerKey, group.Key.ProductKey,
                    group.Max(line => line.ProductName)!, group.Key.Month, group.Sum(line => line.Turnover)))
                .ToListAsync(cancellationToken);
        }

        return Result.Success(BuyerFlowCalculator.Build(period, query, buyers, products, codes));
    }
}
