using BuildingBlocks.Application.Text;

namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

// TODO(merge): replace with Insights/Shared/KeyMonthSum.
/// <summary>One product in one stored month: its dollars.</summary>
public sealed record SeasonalSum(DateOnly Month, string Key, string Name, decimal Turnover);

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

    public static SeasonalityDto Build(IReadOnlyList<ReportPeriod> stored, IReadOnlyList<SeasonalSum> sums,
        IReadOnlyDictionary<string, string> codes, bool onlySeasonal, string? search, int page, int pageSize)
    {
        var whole = stored.Where(period => period.IsWholeMonth).Select(period => period.Month).Order().ToList();
        DateOnly? first = whole.Count == 0 ? null : whole[0];
        DateOnly? last = whole.Count == 0 ? null : whole[^1];
        if (whole.Count < MinWholeMonths)
            return new SeasonalityDto(false, whole.Count, first, last, [], [], 0, [], page, pageSize, 0);

        var wholeSet = whole.ToHashSet();
        var years = new int[12];
        foreach (var month in whole)
            years[month.Month - 1]++;
        var inWhole = sums.Where(sum => wholeSet.Contains(sum.Month)).ToList();

        var products = inWhole.GroupBy(sum => sum.Key)
            .Select(group => Evaluate(group.Key, group.MaxBy(sum => sum.Month)!.Name, group.ToList(), years))
            .Where(product => product is not null)
            .Select(product => product!)
            .OrderByDescending(product => product.PeakIndex).ThenBy(product => product.Name, StringComparer.Ordinal)
            .ToList();

        var newest = stored.Max(period => period.Month);
        int[] next = [newest.AddMonths(1).Month, newest.AddMonths(2).Month];
        var soon = products.Where(product => product.Seasonal && next.Contains(product.PeakFrom)).ToList();

        var words = SearchWords.Words(search);
        var chosen = products.Where(product => !onlySeasonal || product.Seasonal)
            .Where(product => Matches(product.Name, codes.GetValueOrDefault(product.Key), words))
            .ToList();

        return new SeasonalityDto(true, whole.Count, first, last,
            Indexes(Values(inWhole, years)).Select(Round).ToList(),
            soon.Take(SoonLimit).Select(product => ToDto(product, codes)).ToList(), soon.Count,
            chosen.Skip((page - 1) * pageSize).Take(pageSize).Select(product => ToDto(product, codes)).ToList(),
            page, pageSize, chosen.Count);
    }

    /// <summary>Null for a product whose year's mean is not above zero.</summary>
    private static Product? Evaluate(string key, string name, IReadOnlyList<SeasonalSum> sums, int[] years)
    {
        var index = Indexes(Values(sums, years));
        if (index.All(value => value == 0m))
            return null;

        var soldMonths = sums.GroupBy(sum => sum.Month).Count(month => month.Sum(sum => sum.Turnover) > 0m);
        var peakFrom = 0;
        for (var month = 1; month < 12; month++)
            if (index[month] + index[(month + 1) % 12] > index[peakFrom] + index[(peakFrom + 1) % 12])
                peakFrom = month;
        var peakIndex = (index[peakFrom] + index[(peakFrom + 1) % 12]) / 2m;
        var seasonal = soldMonths >= MinMonthsSold && index.Max() >= SeasonalIndex;
        return new Product(key, name, index, seasonal, peakFrom + 1, peakIndex);
    }

    /// <summary>Dollars of each calendar month averaged over the whole stored months of that calendar month.</summary>
    private static decimal[] Values(IEnumerable<SeasonalSum> sums, int[] years)
    {
        var values = new decimal[12];
        foreach (var sum in sums)
            values[sum.Month.Month - 1] += sum.Turnover;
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

    // TODO(merge): replace with the Insights/Shared names helper (I-3).
    /// <summary>Every word of the search is in the name or in the code, case ignored.</summary>
    private static bool Matches(string name, string? code, IReadOnlyList<string> words) =>
        words.All(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)
            || (code?.Contains(word, StringComparison.OrdinalIgnoreCase) ?? false));

    private static decimal Round(decimal value) => Math.Round(value, 2);
}
