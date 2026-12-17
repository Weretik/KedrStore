using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>One product's movement in the chosen month: stock at its start and at its end.</summary>
public sealed record MonthStock(string Code, decimal Start, decimal End);

/// <summary>
/// R-22 «на складі був нуль» (owner 2026-12-17): a sagging product whose stock in the chosen month started or ended at
/// zero or below; then the sales fell because the goods were missing, not because buyers took less. The sales name
/// gets its code by S-6 (<see cref="CodeResolver"/>); without a movement row for that month there is no mark.
/// </summary>
public sealed class StockOutMarks
{
    private readonly CodeResolver? resolver;
    private readonly HashSet<string> empty;

    private StockOutMarks(CodeResolver? resolver, HashSet<string> empty)
    {
        this.resolver = resolver;
        this.empty = empty;
    }

    /// <summary>No marks: buyers, or no movement uploaded for the month.</summary>
    public static StockOutMarks None { get; } = new(null, []);

    public static StockOutMarks Create(CodeResolver resolver, IEnumerable<MonthStock> stocks) =>
        new(resolver, stocks.Where(stock => stock.Start <= 0m || stock.End <= 0m)
            .Select(stock => stock.Code)
            .ToHashSet(StringComparer.Ordinal));

    /// <param name="key">The sales name key of the product.</param>
    public bool WasOut(string key) =>
        resolver?.Resolve(key).Code is { } code && empty.Contains(code);
}
