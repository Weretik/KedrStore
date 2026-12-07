using Sales.Domain.Orders.ValueObjects;

namespace Sales.Application.Abstractions.Persistence;

/// <param name="OrderId">The order the key made; for a workspace checkout, its first order.</param>
/// <param name="CheckoutId">The checkout whose orders a replay returns (spec sales/010 R-04); null for one order.</param>
public sealed record CreateOrderIdempotencyRecord(
    string Operation,
    string IdempotencyKey,
    string RequestHash,
    OrderId OrderId,
    string OrderNumber,
    OneCOrderSyncStatus SyncStatus,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    Guid? CheckoutId = null);
