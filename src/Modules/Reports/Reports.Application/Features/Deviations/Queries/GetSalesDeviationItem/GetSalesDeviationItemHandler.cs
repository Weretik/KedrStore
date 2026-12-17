using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviationItem;

/// <summary>
/// R-16: reads the lines of one product (or buyer) in every stored month, grouped by month and by the other side, and
/// compares them with <see cref="DeviationRules"/> the same way as the report row. Turnover counts dollars only.
/// </summary>
public sealed class GetSalesDeviationItemHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesDeviationItemQuery, Result<SalesDeviationItemDto>>
{
    public const int PartsLimit = 8;

    public async ValueTask<Result<SalesDeviationItemDto>> Handle(GetSalesDeviationItemQuery query,
        CancellationToken cancellationToken)
    {
        var picked = await StoredMonths.PickAsync(db, query.Month, cancellationToken);
        if (picked is null)
            return Result<SalesDeviationItemDto>.NotFound("Цей місяць ще не завантажено.");
        var lastYear = query.Base == ComparisonBase.LastYear;
        if (lastYear && picked.LastYear is null)
            return Result<SalesDeviationItemDto>.NotFound("Того самого місяця минулого року ще не завантажено.");
        var target = picked.Target;
        IReadOnlyList<ReportPeriod> compared = lastYear ? [picked.LastYear!.Value] : picked.Usual;

        var byTurnover = query.Measure == DeviationMeasure.Turnover;
        var buyers = query.Subject == DeviationSubject.Buyers;
        var key = query.Key;
        var lines = db.SalesLines.AsNoTracking()
            .Where(line => buyers ? line.BuyerKey == key : line.ProductKey == key);
        if (byTurnover)
            lines = lines.Where(line => line.Currency == CurrencyCode.Usd);
        var sums = await (buyers
                ? lines.Select(line => new { line.Month, Name = line.BuyerName, PartKey = line.ProductKey, PartName = line.ProductName, line.Quantity, line.Turnover })
                : lines.Select(line => new { line.Month, Name = line.ProductName, PartKey = line.BuyerKey, PartName = line.BuyerName, line.Quantity, line.Turnover }))
            .GroupBy(line => new { line.Month, line.PartKey })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.PartKey,
                Name = group.Max(line => line.Name)!,
                PartName = group.Max(line => line.PartName)!,
                Amount = byTurnover ? group.Sum(line => line.Turnover) : group.Sum(line => line.Quantity),
            })
            .ToListAsync(cancellationToken);
        if (sums.Count == 0)
            return Result<SalesDeviationItemDto>.NotFound(buyers ? "Цього покупця немає у звітах." : "Цього товару немає у звітах.");

        var kind = buyers ? NameLinkKind.Buyer : NameLinkKind.Product;
        var code = await db.NameLinks.AsNoTracking()
            .Where(link => link.Kind == kind && link.NameKey == key)
            .Select(link => link.TargetCode)
            .FirstOrDefaultAsync(cancellationToken);

        var share = DeviationRules.Share(target);
        Trend Compare(Func<DateOnly, decimal> amount)
        {
            var previous = compared.Select(month => DeviationRules.ToWholeMonth(amount(month.Month), month)).ToList();
            return lastYear
                ? DeviationRules.EvaluateAgainstLastYear(previous[0], amount(target.Month), share, 30)
                : DeviationRules.Evaluate(previous, amount(target.Month), share, 30);
        }

        var total = Compare(month => sums.Where(sum => sum.Month == month).Sum(sum => sum.Amount));
        var parts = sums.GroupBy(sum => sum.PartKey)
            .Select(group =>
            {
                var trend = Compare(month => group.Where(sum => sum.Month == month).Sum(sum => sum.Amount));
                return new ItemPartDto(group.Key, group.OrderByDescending(sum => sum.Month).First().PartName,
                    trend.Usual, trend.Current, trend.Difference);
            })
            .Where(part => part.Difference != 0m)
            // The parts that move the total's way come first: the buyers who took less of a sagging product.
            .OrderByDescending(part => Math.Sign(part.Difference) == Math.Sign(total.Difference))
            .ThenByDescending(part => Math.Abs(part.Difference))
            .ThenBy(part => part.Name)
            .ToList();
        var others = parts.Skip(PartsLimit).ToList();
        var usualWhole = share == 0m ? 0m : Math.Round(total.Usual / share, 2);
        var meanWhole = share == 0m ? 0m : Math.Round(total.Mean / share, 2);

        return Result.Success(new SalesDeviationItemDto(
            key, sums.OrderByDescending(sum => sum.Month).First().Name, code,
            buyers ? "buyers" : "products", byTurnover ? "turnover" : "quantity", lastYear ? "lastYear" : "usual",
            target.Month, target.IsWholeMonth, total.Usual, total.Current, total.Difference, total.DifferencePercent,
            usualWhole,
            picked.All.Select(period =>
            {
                var amount = sums.Where(sum => sum.Month == period.Month).Sum(sum => sum.Amount);
                return new ItemMonthDto(period.Month, amount, Math.Round(DeviationRules.ToWholeMonth(amount, period), 2),
                    period.IsWholeMonth);
            }).ToList(),
            parts.Take(PartsLimit).ToList(), others.Count, others.Sum(part => part.Difference),
            total.Mean, meanWhole));
    }
}
