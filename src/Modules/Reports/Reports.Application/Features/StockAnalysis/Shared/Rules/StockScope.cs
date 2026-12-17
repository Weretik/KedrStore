using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.StockAnalysis.Shared.Rules;

/// <summary>
/// The chosen month <c>M</c> (S-23) and its window: the stored whole movement months among the 12 calendar months up
/// to <c>M</c>, plus <c>M</c> itself when it is the running (partial) month the owner asked for (2026-12-17). Caches each code's price and «під замовлення» flag for <c>M</c>.
/// </summary>
public sealed class StockScope
{
    public const string NothingStored = "Рух товарів ще не завантажено.";
    public const string NotStored = "Цей місяць руху товарів не завантажено.";

    private readonly Dictionary<string, decimal?> _prices = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _toOrder = new(StringComparer.Ordinal);

    private StockScope(StockData data, int month)
    {
        Data = data;
        Month = month;
        Window = Enumerable.Range(Math.Max(0, month - 11), month - Math.Max(0, month - 11) + 1)
            .Where(data.HasMovement)
            .Where(index => index == month
                            || !data.StockMonths.Single(stored => stored.Month == data.Timeline[index]).IsPartial)
            .ToList();
    }

    public StockData Data { get; }

    /// <summary>The index of <c>M</c> in the timeline.</summary>
    public int Month { get; }

    public DateOnly MonthDate => Data.Timeline[Month];
    public IReadOnlyList<int> Window { get; }
    public IReadOnlyList<DateOnly> WindowMonths => Window.Select(index => Data.Timeline[index]).ToList();

    /// <summary>The stored whole movement months, oldest first.</summary>
    public static IReadOnlyList<DateOnly> WholeMonths(StockData data) =>
        data.StockMonths.Where(month => !month.IsPartial).Select(month => month.Month).ToList();

    /// <summary>
    /// <paramref name="month"/> (any day of it, a running month too) or, when null, the newest whole movement month.
    /// </summary>
    public static Result<StockScope> For(StockData data, DateOnly? month)
    {
        var whole = WholeMonths(data);
        if (data.StockMonths.Count == 0)
            return Result<StockScope>.NotFound(NothingStored);
        var chosen = month is { } day ? StockTimeline.First(day) : whole.Count > 0 ? whole[^1] : data.NewestStockMonth!.Month;
        return data.StockMonths.Any(stored => stored.Month == chosen)
            ? Result.Success(new StockScope(data, data.Timeline.IndexOf(chosen)))
            : Result<StockScope>.NotFound(NotStored);
    }

    /// <summary>S-17: the base of a forecast is the newest whole movement month before the target month.</summary>
    public static Result<StockScope> ForTarget(StockData data, DateOnly? target)
    {
        var whole = WholeMonths(data);
        if (whole.Count == 0)
            return Result<StockScope>.NotFound(NothingStored);
        var first = target is { } day ? StockTimeline.First(day) : whole[^1].AddMonths(1);
        var before = whole.Where(month => month < first).ToList();
        return before.Count == 0
            ? Result<StockScope>.NotFound(NotStored)
            : Result.Success(new StockScope(data, data.Timeline.IndexOf(before[^1])));
    }

    public IEnumerable<ProductSeries> Products => Data.Products.Values;

    /// <summary>The <paramref name="count"/> calendar months up to <c>M</c>, oldest first (S-12 rows, S-19, S-21).</summary>
    public IReadOnlyList<DateOnly> MonthsUpTo(int count) =>
        Enumerable.Range(0, count).Select(back => MonthDate.AddMonths(back - count + 1)).ToList();

    public decimal? Price(ProductSeries series)
    {
        if (!_prices.TryGetValue(series.Code, out var price))
            _prices[series.Code] = price = StockRules.Price(series, Month);
        return price;
    }

    /// <summary>The price rounded to cents, or null («немає ціни»).</summary>
    public decimal? RoundedPrice(ProductSeries series) =>
        Price(series) is { } price ? StockRules.Money(price) : null;

    /// <summary>Quantity × price in dollars (0 without a price).</summary>
    public decimal Money(ProductSeries series, decimal quantity) => quantity * (Price(series) ?? 0m);

    public bool IsToOrder(ProductSeries series)
    {
        if (!_toOrder.TryGetValue(series.Code, out var toOrder))
            _toOrder[series.Code] = toOrder = ToOrderRule.IsToOrder(series, Window);
        return toOrder;
    }

    public decimal Stock(ProductSeries series) => StockRules.Stock(series, Month);
    public decimal Average(ProductSeries series, int months = 12) => StockRules.Average(series, Month, months);
    public decimal Median(ProductSeries series, int months = 12) => StockRules.Median(series, Month, months);
    public SlowKind Slow(ProductSeries series) => SlowRules.Classify(series, Month, IsToOrder(series));
}
