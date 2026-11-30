using BuildingBlocks.Domain.Results;

namespace BuildingBlocks.Domain.Monetary;

/// <summary>
/// An amount in one currency (spec sales/010). Amounts of different currencies are never added: that is an error, not a
/// number. Arithmetic is checked, so an overflow is an error too.
/// </summary>
public readonly record struct Money
{
    private Money(decimal amount, CurrencyCode currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }

    public static DomainResult<Money> Create(decimal amount, CurrencyCode currency)
        => currency.IsDefined ? new Money(amount, currency) : MoneyErrors.CurrencyRequired();

    public static Money Zero(CurrencyCode currency) => Create(0m, currency).Value;

    public DomainResult<Money> Add(Money other)
    {
        if (Currency != other.Currency)
            return MoneyErrors.CurrencyMismatch(Currency, other.Currency);
        try
        {
            return new Money(checked(Amount + other.Amount), Currency);
        }
        catch (OverflowException)
        {
            return MoneyErrors.Overflow();
        }
    }

    public DomainResult<Money> Multiply(int quantity)
    {
        try
        {
            return new Money(checked(Amount * quantity), Currency);
        }
        catch (OverflowException)
        {
            return MoneyErrors.Overflow();
        }
    }

    public override string ToString()
        => Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + Currency.Symbol;
}
