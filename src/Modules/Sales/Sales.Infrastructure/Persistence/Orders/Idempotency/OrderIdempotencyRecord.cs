using Sales.Domain.Orders.ValueObjects;

namespace Sales.Infrastructure.Persistence.Orders.Idempotency;

internal sealed class OrderIdempotencyRecord
{
    public long Id { get; set; }
    public string Operation { get; set; } = null!;
    public string IdempotencyKey { get; set; } = null!;
    public string RequestHash { get; set; } = null!;
    /// <summary>The first order the key made; for a workspace checkout, its hryvnia order or its only order.</summary>
    public OrderId OrderId { get; set; }
    /// <summary>The checkout whose orders a replay returns (spec sales/010 R-04); null for a single order.</summary>
    public Guid? CheckoutId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
}
