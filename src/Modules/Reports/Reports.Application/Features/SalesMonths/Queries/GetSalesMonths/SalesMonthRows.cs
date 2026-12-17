using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.SalesMonths.Queries.GetSalesMonths;

/// <summary>A stored sales month as the upload page lists it.</summary>
public sealed record StoredSalesMonth(DateOnly Month, DateOnly PeriodFrom, DateOnly PeriodTo, string SourceName,
    DateTimeOffset UploadedAt);

/// <summary>One month's lines grouped in SQL: lines, distinct buyers, quantity and USD turnover only.</summary>
public sealed record SalesMonthTotals(DateOnly Month, int Lines, int Buyers, decimal Quantity, decimal Dollars);

/// <summary>A distinct product name key sold in a month.</summary>
public sealed record SalesMonthName(DateOnly Month, string Key);

/// <summary>
/// R-17: joins the stored months with their totals and counts, per month, the product names the stock code
/// resolver (reports/003 S-6) gives no code and that are not «Не товар». Pure, so the unit tests cover it.
/// </summary>
public static class SalesMonthRows
{
    public static IReadOnlyList<SalesMonthDto> Build(
        IReadOnlyList<StoredSalesMonth> months,
        IReadOnlyList<SalesMonthTotals> totals,
        IReadOnlyList<SalesMonthName> names,
        CodeResolver resolver)
    {
        var byMonth = totals.ToDictionary(total => total.Month);
        var withoutCode = names
            .Where(name => resolver.Resolve(name.Key).Source == CodeSource.None)
            .GroupBy(name => name.Month)
            .ToDictionary(group => group.Key, group => group.Select(name => name.Key).Distinct().Count());

        return months
            .OrderByDescending(month => month.Month)
            .Select(month =>
            {
                var total = byMonth.GetValueOrDefault(month.Month) ?? new SalesMonthTotals(month.Month, 0, 0, 0m, 0m);
                return new SalesMonthDto(
                    month.Month, month.PeriodFrom, month.PeriodTo,
                    ReportPeriod.FromStorage(month.PeriodFrom, month.PeriodTo).IsWholeMonth,
                    month.SourceName, month.UploadedAt, total.Lines, total.Buyers, total.Quantity, total.Dollars,
                    withoutCode.GetValueOrDefault(month.Month));
            })
            .ToList();
    }
}
