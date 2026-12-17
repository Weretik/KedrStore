using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockUploads.Queries.GetStockMonths;

/// <summary>A stored month as S-5 lists it: what the month entity holds besides its rows.</summary>
public sealed record StoredStockMonth(DateOnly Month, string SourceName, int SkippedRows, DateTimeOffset UploadedAt);

/// <summary>S-5: sizes, new codes, negatives, totals, differences with sales and start mismatches per month. Pure.</summary>
public static class StockMonthChecks
{
    public const int MaxExamples = 20;

    public static IReadOnlyList<StockMonthDto> Build(StockData data, IReadOnlyList<StoredStockMonth> stored)
    {
        var info = data.StockMonths.ToDictionary(month => month.Month);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<StockMonthDto>();
        foreach (var month in stored.OrderBy(month => month.Month))
        {
            var k = data.Timeline.IndexOf(month.Month);
            var rows = data.Products.Values.Where(series => series.Movement[k] is not null)
                .Select(series => (Series: series, Cell: series.Movement[k]!.Value))
                .ToList();
            var negative = rows.Where(row => row.Cell is { Start: < 0 } or { In: < 0 } or { Out: < 0 } or { End: < 0 })
                .OrderBy(row => row.Series.Code, StringComparer.Ordinal)
                .ToList();
            var newCodes = rows.Count(row => seen.Add(row.Series.Code));
            var period = info[month.Month];
            result.Add(new StockMonthDto(month.Month, period.PeriodFrom, period.PeriodTo, period.IsPartial, rows.Count,
                rows.Count, newCodes, negative.Count,
                negative.Take(MaxExamples).Select(row => new NegativeStockRowDto(row.Series.Code, row.Series.Name,
                    row.Cell.Start, row.Cell.In, row.Cell.Out, row.Cell.End)).ToList(),
                month.SkippedRows, rows.Sum(row => row.Cell.In), rows.Sum(row => row.Cell.Out),
                rows.Sum(row => row.Cell.End),
                data.Products.Values.Count(series => DiscrepancyRules.Difference(series, k) is not null),
                StartMismatches(data, k), month.SourceName, month.UploadedAt));
        }

        result.Reverse();
        return result;
    }

    /// <summary>Codes whose start in <paramref name="k"/> differs from the end in the month before (0 without a row).</summary>
    public static int? StartMismatches(StockData data, int k)
    {
        if (!data.HasMovement(k - 1))
            return null;
        return data.Products.Values.Count(series =>
            (series.Movement[k]?.Start ?? 0m) != (series.Movement[k - 1]?.End ?? 0m));
    }
}
