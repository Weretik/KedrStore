using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetYearOverYear;

/// <summary>R-17: builds the year-over-year answer from the grouped dollar sums; pure, so the rules are tested apart.</summary>
public static class YearOverYearCalculator
{
    public const int TopLimit = 8;

    /// <param name="sums">One row per key and month of the period and of its base, dollars only.</param>
    /// <param name="codes">Linked Admin codes by name key.</param>
    public static YearOverYearDto Build(SalesPeriod period, GetYearOverYearQuery query, IReadOnlyList<KeyMonthSum> sums,
        IReadOnlyDictionary<string, string> codes)
    {
        var subject = query.Subject == DeviationSubject.Buyers ? "buyers" : "products";
        var group = query.Group.ToString().ToLowerInvariant();
        var current = sums.Where(sum => period.Contains(sum.Month)).Sum(sum => sum.Dollars);
        if (!period.HasLastYear)
        {
            var none = new YearOverYearGroupDto(0, 0m);
            return new YearOverYearDto(period.ToDto(), subject, group,
                new YearOverYearTurnoverDto(current, null, null, null),
                new YearOverYearSummaryDto(none, none, none), [], [], [], query.Page, query.PageSize, 0);
        }

        var rows = sums.GroupBy(sum => sum.Key)
            .Select(key => Row(period, key.Key, key.ToList(), codes.GetValueOrDefault(key.Key)))
            .ToList();
        var growth = rows.Where(IsGrowth).ToList();
        var decline = rows.Where(IsDecline).ToList();
        var fresh = rows.Where(IsNew).ToList();
        var baseTotal = rows.Sum(row => row.Base);

        var listed = (query.Group switch
            {
                YearOverYearGroup.Growth => growth,
                YearOverYearGroup.Decline => decline,
                YearOverYearGroup.New => fresh,
                _ => rows,
            })
            .Where(row => InsightNames.Matches(query.Search, row.Name, row.Code))
            .OrderByDescending(row => Math.Abs(row.Difference)).ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();

        return new YearOverYearDto(period.ToDto(), subject, group,
            new YearOverYearTurnoverDto(current, baseTotal, current - baseTotal, Percent(current - baseTotal, baseTotal)),
            new YearOverYearSummaryDto(Summary(growth), Summary(decline), Summary(fresh)),
            growth.OrderByDescending(row => row.Difference).ThenBy(row => row.Name, StringComparer.Ordinal)
                .Take(TopLimit).ToList(),
            decline.OrderBy(row => row.Difference).ThenBy(row => row.Name, StringComparer.Ordinal)
                .Take(TopLimit).ToList(),
            InsightPaging.Page(listed, query.Page, query.PageSize), query.Page, query.PageSize, listed.Count);
    }

    private static bool IsGrowth(YearOverYearRowDto row) => row.Difference > 0m && row.Base > 0m;

    private static bool IsDecline(YearOverYearRowDto row) =>
        row.Difference < 0m && (row.Current > 0m || row.Base > 0m);

    private static bool IsNew(YearOverYearRowDto row) => row.Base == 0m && row.Current > 0m;

    private static YearOverYearGroupDto Summary(IReadOnlyList<YearOverYearRowDto> rows) =>
        new(rows.Count, rows.Sum(row => row.Difference));

    private static decimal? Percent(decimal difference, decimal baseValue) =>
        baseValue == 0m ? null : Math.Round(difference / baseValue * 100m, 1);

    private static YearOverYearRowDto Row(SalesPeriod period, string key, IReadOnlyList<KeyMonthSum> sums, string? code)
    {
        var months = period.Months.Zip(period.BaseMonths, (month, baseMonth) => new YearOverYearMonthDto(month,
                period.ScaleBase(baseMonth, sums.Where(sum => sum.Month == baseMonth).Sum(sum => sum.Dollars)),
                sums.Where(sum => sum.Month == month).Sum(sum => sum.Dollars)))
            .ToList();
        var baseValue = months.Sum(month => month.Base);
        var current = months.Sum(month => month.Current);
        return new YearOverYearRowDto(key, InsightNames.Latest(sums), code, baseValue, current, current - baseValue,
            Percent(current - baseValue, baseValue), months);
    }
}
