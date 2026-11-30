namespace Sales.Api.Endpoints.Orders.GetOrderById;

/// <param name="Currency">«UAH» or «USD»: the currency of every amount of the order (spec sales/010).</param>
/// <param name="CheckoutId">The workspace checkout that made the order; null for older orders, site orders, and «createAdminOrder».</param>
/// <param name="LinkedOrders">The other orders of the same checkout; empty when there are none.</param>
public sealed record GetAdminOrderDetailResponse(
    long OrderId,
    string OrderNumber,
    DateTimeOffset CreatedAtUtc,
    GetAdminOrderCounterpartyResponse Counterparty,
    string? Comment,
    IReadOnlyList<GetAdminOrderLineResponse> Lines,
    decimal TotalAmount,
    GetAdminOrderSyncResponse Sync,
    string Currency,
    Guid? CheckoutId,
    IReadOnlyList<GetAdminLinkedOrderResponse> LinkedOrders);

/// <summary>Another order of the same checkout, in its own currency.</summary>
public sealed record GetAdminLinkedOrderResponse(long OrderId, string OrderNumber, string Currency);
