using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

/// <summary>Spec reports/002 R-20: month indexes, peaks and the «soon» list from the grouped sums; pure.</summary>
public static class SeasonalityCalculator
{
    public const int MinWholeMonths = 12;
    public const int MinMonthsSold = 4;
    public const decimal SeasonalIndex = 1.30m;
    public const decimal StrongIndex = 1.25m;
    public const decimal AboveIndex = 1.00m;
    public const int SoonLimit = 12;

    private sealed record Product(string Key, string Name, decimal[] Index, bool Seasonal, int PeakFrom,
        decimal PeakIndex);

    /// <param name="stored">Every stored month, whole or running.</param>
    /// <param name="sums">One row per product and whole stored month, dollars only.</param>
    /// <param name="codes">Linked Admin codes by name key.</param>
    public static SeasonalityDto Build(IReadOnlyList<ReportPeriod> stored, GetSalesSeasonalityQuery query,
        IReadOnlyList<KeyMonthSum> sums, IReadOnlyDictionary<string, string> codes)
    {
        var whole = stored.Where(period => period.IsWholeMonth).Select(period => period.Month).Order().ToList();
        DateOnly? first = whole.Count == 0 ? null : whole[0];
        DateOnly? last = whole.Count == 0 ? null : whole[^1];
        if (whole.Count < MinWholeMonths)
            return new SeasonalityDto(false, whole.Count, first, last, [], [], 0, [], query.Page, query.PageSize, 0);

        var wholeSet = whole.ToHashSet();
        var years = new int[12];
        foreach (var month in whole)
            years[month.Month - 1]++;
        var inWhole = sums.Where(sum => wholeSet.Contains(sum.Month)).ToList();

        var products = inWhole.GroupBy(sum => sum.Key)
            .Select(group => Evaluate(group.Key, InsightNames.Latest(group), group.ToList(), years))
            .Where(product => product is not null)
            .Select(product => product!)
            .OrderByDescending(product => product.PeakIndex).ThenBy(product => product.Name, StringComparer.Ordinal)
            .ToList();

        var newest = stored.Max(period => period.Month);
        int[] next = [newest.AddMonths(1).Month, newest.AddMonths(2).Month];
        var soon = products.Where(product => product.Seasonal && next.Contains(product.PeakFrom)).ToList();

        var chosen = products.Where(product => !query.OnlySeasonal || product.Seasonal)
            .Where(product => InsightNames.Matches(query.Search, product.Name, codes.GetValueOrDefault(product.Key)))
            .ToList();

        return new SeasonalityDto(true, whole.Count, first, last,
            Indexes(Values(inWhole, years)).Select(Round).ToList(),
            soon.Take(SoonLimit).Select(product => ToDto(product, codes)).ToList(), soon.Count,
            InsightPaging.Page(chosen, query.Page, query.PageSize).Select(product => ToDto(product, codes)).ToList(),
            query.Page, query.PageSize, chosen.Count);
    }

    /// <summary>Null for a product whose year's mean is not above zero.</summary>
    private static Product? Evaluate(string key, string name, IReadOnlyList<KeyMonthSum> sums, int[] years)
    {
        var index = Indexes(Values(sums, years));
        if (index.All(value => value == 0m))
            return null;

        var soldMonths = sums.GroupBy(sum => sum.Month).Count(month => month.Sum(sum => sum.Dollars) > 0m);
        var peakFrom = 0;
        for (var month = 1; month < 12; month++)
            if (index[month] + index[(month + 1) % 12] > index[peakFrom] + index[(peakFrom + 1) % 12])
                peakFrom = month;
        var peakIndex = (index[peakFrom] + index[(peakFrom + 1) % 12]) / 2m;
        var seasonal = soldMonths >= MinMonthsSold && index.Max() >= SeasonalIndex;
        return new Product(key, name, index, seasonal, peakFrom + 1, peakIndex);
    }

    /// <summary>Dollars of each calendar month averaged over the whole stored months of that calendar month.</summary>
    private static decimal[] Values(IEnumerable<KeyMonthSum> sums, int[] years)
    {
        var values = new decimal[12];
        foreach (var sum in sums)
            values[sum.Month.Month - 1] += sum.Dollars;
        for (var month = 0; month < 12; month++)
            values[month] = years[month] == 0 ? 0m : values[month] / years[month];
        return values;
    }

    /// <summary>Each month's value over the mean of the twelve; all zero when the mean is not above zero.</summary>
    private static decimal[] Indexes(decimal[] values)
    {
        var mean = values.Sum() / 12m;
        return values.Select(value => mean <= 0m ? 0m : value / mean).ToArray();
    }

    private static SeasonalProductDto ToDto(Product product, IReadOnlyDictionary<string, string> codes) =>
        new(product.Key, product.Name, codes.GetValueOrDefault(product.Key), product.Index.Select(Round).ToList(),
            product.PeakFrom, product.PeakFrom % 12 + 1, Round(product.PeakIndex),
            product.PeakFrom == 1 ? 12 : product.PeakFrom - 1);

    private static decimal Round(decimal value) => Math.Round(value, 2);
}
