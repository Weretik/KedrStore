namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

/// <summary>
/// Spec reports/002 R-21: the stored months (one short read), the buyer's dollars per product and month in the window,
/// every buyer's dollars per product in the window (both grouped in SQL), the codes (one read), then
/// <see cref="SuggestionsCalculator"/>. Hryvnia lines are left out.
/// </summary>
public sealed class GetBuyerSuggestionsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetBuyerSuggestionsQuery, Result<BuyerSuggestionsDto>>
{
    public const int WindowMonths = 12;

    public async ValueTask<Result<BuyerSuggestionsDto>> Handle(GetBuyerSuggestionsQuery query,
        CancellationToken cancellationToken)
    {
        var buyerKey = ReportName.KeyOf(query.Buyer);
        var window = (await db.SalesMonths.AsNoTracking()
                .Select(month => month.PeriodFrom)
                .ToListAsync(cancellationToken))
            .Select(from => new DateOnly(from.Year, from.Month, 1))
            .Distinct()
            .OrderDescending()
            .Take(WindowMonths)
            .Order()
            .ToList();

        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking().Where(line => line.Currency == usd && window.Contains(line.Month));
        var own = await lines.Where(line => line.BuyerKey == buyerKey)
            .GroupBy(line => new { line.Month, line.ProductKey })
            .Select(group => new BuyerMonthSum(group.Key.Month, group.Key.ProductKey,
                group.Max(line => line.ProductName)!, group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);
        if (own.Count == 0)
            return Result<BuyerSuggestionsDto>.NotFound("Цей покупець не купував за останні 12 місяців.");

        var buyerName = await lines.Where(line => line.BuyerKey == buyerKey)
            .MaxAsync(line => line.BuyerName, cancellationToken);
        var all = await lines
            .GroupBy(line => new { line.BuyerKey, line.ProductKey })
            .Select(group => new BuyerProductSum(group.Key.BuyerKey, group.Key.ProductKey,
                group.Max(line => line.ProductName)!, group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);

        // TODO(merge): replace with the Insights/Shared names helper (I-3).
        var productKeys = all.Select(sum => sum.ProductKey).Distinct().ToArray();
        var links = await db.NameLinks.AsNoTracking()
            .Where(link => link.TargetCode != null
                && ((link.Kind == NameLinkKind.Product && productKeys.Contains(link.NameKey))
                    || (link.Kind == NameLinkKind.Buyer && link.NameKey == buyerKey)))
            .Select(link => new { link.Kind, link.NameKey, link.TargetCode })
            .ToListAsync(cancellationToken);
        var productCodes = links.Where(link => link.Kind == NameLinkKind.Product)
            .ToDictionary(link => link.NameKey, link => link.TargetCode!);
        var buyerCode = links.FirstOrDefault(link => link.Kind == NameLinkKind.Buyer)?.TargetCode;

        return Result.Success(SuggestionsCalculator.Build(buyerKey, buyerName, buyerCode, window, own, all,
            productCodes));
    }
}
