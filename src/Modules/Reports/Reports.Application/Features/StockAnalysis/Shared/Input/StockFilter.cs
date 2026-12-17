using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Input;

/// <summary>The search and group of a stock list: every word in the name or the code, the group exactly (case ignored).</summary>
public static class StockFilter
{
    public static bool Matches(IStockListQuery query, ProductSeries series) =>
        (string.IsNullOrWhiteSpace(query.Group) ||
         string.Equals(series.Group, query.Group.Trim(), StringComparison.OrdinalIgnoreCase)) &&
        InsightNames.Matches(query.Search, series.Name, series.Code);

    /// <summary>The page of <paramref name="rows"/> (25, 50 or 100 rows).</summary>
    public static IReadOnlyList<T> Page<T>(IReadOnlyList<T> rows, IInsightPageQuery query) =>
        InsightPaging.Page(rows, query.Page, query.PageSize);
}
