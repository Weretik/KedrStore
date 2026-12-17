using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Insights.Shared;

/// <summary>
/// I-6: one product or buyer in one month, as a grouped read gives it: its name (the stored text of that month) and its
/// dollars (spec reports/002: hryvnia lines are left out before grouping).
/// </summary>
public sealed record KeyMonthSum(DateOnly Month, string Key, string Name, decimal Dollars)
{
    /// <summary>One grouped read: a row per product (or buyer) and month of <paramref name="months"/>, dollars only.</summary>
    public static async Task<IReadOnlyList<KeyMonthSum>> LoadAsync(IReadReportsDbContext db, DeviationSubject subject,
        IReadOnlyCollection<DateOnly> months, CancellationToken cancellationToken)
    {
        var wanted = months.ToArray();
        var usd = CurrencyCode.Usd;
        var lines = db.SalesLines.AsNoTracking().Where(line => line.Currency == usd && wanted.Contains(line.Month));
        return await (subject == DeviationSubject.Buyers
                ? lines.Select(line => new { line.Month, Key = line.BuyerKey, Name = line.BuyerName, line.Turnover })
                : lines.Select(line => new { line.Month, Key = line.ProductKey, Name = line.ProductName, line.Turnover }))
            .GroupBy(line => new { line.Month, line.Key })
            .Select(group => new KeyMonthSum(group.Key.Month, group.Key.Key, group.Max(line => line.Name)!,
                group.Sum(line => line.Turnover)))
            .ToListAsync(cancellationToken);
    }
}
