
namespace Sales.Application.Features.Orders.Queries.GetOrderById;

/// <param name="Currency">«UAH» or «USD»: the currency of every amount of the order (spec sales/010).</param>
/// <param name="CheckoutId">The workspace checkout that made the order; null for older orders, site orders, and «createAdminOrder».</param>
/// <param name="LinkedOrders">The other orders of the same checkout; empty when there are none.</param>
public sealed record OrderDetailDto(
    long OrderId,
    string OrderNumber,
    DateTimeOffset CreatedAtUtc,
    OrderCounterpartyDto Counterparty,
    string? Comment,
    IReadOnlyList<OrderLineDto> Lines,
    decimal TotalAmount,
    OrderSyncDto Sync,
    string Currency,
    Guid? CheckoutId,
    IReadOnlyList<LinkedOrderDto> LinkedOrders);

public sealed record OrderCounterpartyDto(
    string CounterpartyId,
    string Name,
    string? Phone);

public sealed record OrderLineDto(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal Amount);

public sealed record OrderSyncDto(
    OneCOrderSyncStatus Status,
    string? OneCDocumentNumber,
    DateTimeOffset? AcceptedAtUtc);

public sealed record LinkedOrderDto(
    long OrderId,
    string OrderNumber,
    string Currency);
