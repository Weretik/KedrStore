using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

/// <summary>
/// Spec reports/002 R-21: the stored months (one short read), the buyer's dollars per product and month in the window
/// with its name, every buyer's dollars per product in the window (both grouped in SQL), the product codes and the
/// buyer's code (two short reads), then <see cref="SuggestionsCalculator"/>. Hryvnia lines are left out.
/// </summary>
public sealed class GetBuyerSuggestionsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetBuyerSuggestionsQuery, Result<BuyerSuggestionsDto>>
{
    public const int WindowMonths = 12;

    public async ValueTask<Result<BuyerSuggestionsDto>> Handle(GetBuyerSuggestionsQuery query,
        CancellationToken cancellationToken)
    {
        var buyerKey = ReportName.KeyOf(query.Buyer);
        var window = (await SalesPeriod.LoadStoredAsync(db, cancellationToken))
            .Select(period => period.Month)
            .Distinct()
            .TakeLast(WindowMonths)
            .ToList();

        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking().Where(line => line.Currency == usd && window.Contains(line.Month));
        var own = await lines.Where(line => line.BuyerKey == buyerKey)
            .GroupBy(line => new { line.Month, line.ProductKey })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.ProductKey,
                ProductName = group.Max(line => line.ProductName)!,
                BuyerName = group.Max(line => line.BuyerName)!,
                Dollars = group.Sum(line => line.Turnover),
            })
            .ToListAsync(cancellationToken);
        if (own.Count == 0)
            return Result<BuyerSuggestionsDto>.NotFound("Цей покупець не купував за останні 12 місяців.");

        var all = await lines
            .GroupBy(line => new { line.BuyerKey, line.ProductKey })
            .Select(group => new BuyerProductTotal(group.Key.BuyerKey, group.Key.ProductKey,
                group.Max(line => line.ProductName)!, group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);

        var productCodes = await InsightNames.CodesAsync(db, NameLinkKind.Product,
            all.Select(sum => sum.ProductKey).Distinct().ToList(), cancellationToken);
        var buyerCodes = await InsightNames.CodesAsync(db, NameLinkKind.Buyer, [buyerKey], cancellationToken);
        var buyerName = InsightNames.Latest(own.Select(row => new KeyMonthSum(row.Month, buyerKey, row.BuyerName, 0m)));
        var products = own.Select(row => new KeyMonthSum(row.Month, row.ProductKey, row.ProductName, row.Dollars)).ToList();
        return Result.Success(SuggestionsCalculator.Build(buyerKey, buyerName, buyerCodes.GetValueOrDefault(buyerKey),
            window, products, all, productCodes));
    }
}
