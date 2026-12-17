using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>
/// Builds <see cref="StockData"/> for the analysis tests through the real join (S-6): movement rows, sales of a code
/// (linked by hand under the name «товар &lt;code&gt;») and the stored months.
/// </summary>
internal sealed class StockSet
{
    private readonly List<StockRowRecord> _rows = [];
    private readonly List<SalesNameSum> _sales = [];
    private readonly Dictionary<DateOnly, DateOnly> _stockMonths = [];
    private readonly HashSet<DateOnly> _salesMonths = [];
    private readonly Dictionary<string, ManualCode> _manual = new(StringComparer.Ordinal);

    public static DateOnly M(int year, int month) => new(year, month, 1);

    /// <summary>Stores whole movement months from <paramref name="from"/> to <paramref name="to"/> (also as sales months).</summary>
    public StockSet Stored(DateOnly from, DateOnly to)
    {
        for (var month = from; month <= to; month = month.AddMonths(1))
        {
            _stockMonths[month] = month.AddMonths(1).AddDays(-1);
            _salesMonths.Add(month);
        }

        return this;
    }

    /// <summary>A running movement month up to <paramref name="day"/>.</summary>
    public StockSet Running(DateOnly month, int day)
    {
        _stockMonths[month] = new DateOnly(month.Year, month.Month, day);
        return this;
    }

    public StockSet Move(string code, DateOnly month, decimal start, decimal @in, decimal @out, decimal end,
        string group = "Ручки")
    {
        _rows.Add(new StockRowRecord(month, code, $"Товар {code} (шт.)", group, start, @in, @out, end));
        return this;
    }

    /// <summary>The same end every month of the range, without in or out.</summary>
    public StockSet Keep(string code, DateOnly from, DateOnly to, decimal end, string group = "Ручки")
    {
        for (var month = from; month <= to; month = month.AddMonths(1))
            Move(code, month, end, 0, 0, end, group);
        return this;
    }

    public StockSet Sell(string code, DateOnly month, decimal quantity, decimal dollars)
    {
        var key = $"продаж {code}";
        _manual[key] = new ManualCode(code, false);
        _sales.Add(new SalesNameSum(key, month, $"Продаж {code}", quantity, dollars, dollars > 0 ? quantity : 0));
        _salesMonths.Add(month);
        return this;
    }

    /// <summary>A sales name nobody resolved.</summary>
    public StockSet SellUnknown(string name, DateOnly month, decimal quantity, decimal dollars)
    {
        _sales.Add(new SalesNameSum(name.ToLowerInvariant(), month, name, quantity, dollars, quantity));
        _salesMonths.Add(month);
        return this;
    }

    public StockData Build() => StockDataBuilder.Build(
        _stockMonths.Select(pair => new StockMonthInfo(pair.Key, pair.Key, pair.Value,
            pair.Value != pair.Key.AddMonths(1).AddDays(-1))).ToList(),
        _salesMonths.Select(month => new SalesMonthInfo(month, true)).ToList(),
        _rows, _sales, _manual, new Dictionary<string, string>());

    public StockScope Scope(DateOnly? month = null) => StockScope.For(Build(), month).Value;
}
