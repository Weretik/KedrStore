using Sales.Domain.Orders.Errors;

namespace Sales.Domain.Orders.ValueObjects;

/// <summary>The calendar day a manager promised the delivery for; 1C keeps it in «Дата дост.» (spec sales/011 R-01).</summary>
public readonly record struct DeliveryDate
{
    public DateOnly Value { get; }

    private DeliveryDate(DateOnly value) => Value = value;

    /// <param name="today">The current day in Kyiv: a new order cannot promise a day that has passed.</param>
    public static DomainResult<DeliveryDate> Create(DateOnly value, DateOnly today)
        => value < today ? OrderErrors.DeliveryDateInPast() : new DeliveryDate(value);

    /// <summary>A stored date; its day may have passed since the order was made.</summary>
    public static DeliveryDate FromStorage(DateOnly value) => new(value);
}
