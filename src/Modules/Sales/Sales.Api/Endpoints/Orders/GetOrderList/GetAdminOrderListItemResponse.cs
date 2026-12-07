namespace Sales.Api.Endpoints.Orders.GetOrderList;

/// <param name="Currency">«UAH» or «USD»: the currency of <paramref name="TotalAmount"/> (spec sales/010).</param>
/// <param name="CheckoutId">The workspace checkout that made the order; null for older orders, site orders, and «createAdminOrder».</param>
public sealed record GetAdminOrderListItemResponse(
    long OrderId,
    string OrderNumber,
    string CounterpartyId,
    string CounterpartyName,
    DateTimeOffset CreatedAtUtc,
    int LineCount,
    decimal TotalAmount,
    string SyncStatus,
    string? OneCDocumentNumber,
    string Currency,
    Guid? CheckoutId);
