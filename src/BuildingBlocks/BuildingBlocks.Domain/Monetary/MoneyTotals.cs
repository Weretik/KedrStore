using BuildingBlocks.Domain.Results;

namespace BuildingBlocks.Domain.Monetary;

/// <summary>
/// Totals kept per currency (spec sales/010): one amount for each currency present, hryvnias first. Different currencies
/// are never added together.
/// </summary>
public sealed class MoneyTotals
{
    public static readonly MoneyTotals Empty = new([]);

    private MoneyTotals(IReadOnlyList<Money> amounts) => Amounts = amounts;

    /// <summary>One total per currency present, hryvnias first.</summary>
    public IReadOnlyList<Money> Amounts { get; }

    public static DomainResult<MoneyTotals> Sum(IEnumerable<Money> amounts)
    {
        ArgumentNullException.ThrowIfNull(amounts);
        var totals = Empty;
        foreach (var amount in amounts)
        {
            var added = totals.Add(amount);
            if (added.IsFailure)
                return added.Error!;
            totals = added.Value;
        }

        return totals;
    }

    public DomainResult<MoneyTotals> Add(Money amount)
    {
        var current = For(amount.Currency);
        var sum = current.Add(amount);
        if (sum.IsFailure)
            return sum.Error!;
        var amounts = Amounts.Where(item => item.Currency != amount.Currency)
            .Append(sum.Value)
            .OrderBy(item => item.Currency.SortOrder)
            .ToArray();
        return new MoneyTotals(amounts);
    }

    /// <summary>The total in <paramref name="currency"/>; zero when nothing is in it.</summary>
    public Money For(CurrencyCode currency)
        => Amounts.FirstOrDefault(item => item.Currency == currency) is { Currency.IsDefined: true } found
            ? found
            : Money.Zero(currency);
}
