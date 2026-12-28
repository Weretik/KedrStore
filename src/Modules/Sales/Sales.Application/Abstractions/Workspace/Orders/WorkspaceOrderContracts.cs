namespace Sales.Application.Abstractions.Workspace.Orders;

/// <param name="DeliveryDate">When to deliver, for every order of the checkout; null or missing leaves it to 1C staff (spec sales/011 R-01).</param>
public sealed record WorkspaceCreateOrderRequest(string CounterpartyId, IReadOnlyList<WorkspaceInputLine> Lines, string QuoteFingerprint, string? Comment,
    DateOnly? DeliveryDate = null);
/// <summary>
/// What a checkout made (spec sales/010 R-04): one order per currency, hryvnias first. The top-level fields describe the
/// first order and stay for the mobile app.
/// </summary>
/// <param name="CheckoutId">The checkout that made <paramref name="Orders"/>; null for an order made before spec sales/010.</param>
public sealed record WorkspaceCreatedOrder(long OrderId, string OrderNumber, decimal TotalAmount, string SyncStatus,
    Guid? CheckoutId, IReadOnlyList<WorkspaceCheckoutOrder> Orders);
/// <param name="Currency">«UAH» or «USD»; every amount of the order is in it.</param>
public sealed record WorkspaceCheckoutOrder(long OrderId, string OrderNumber, string Currency, decimal TotalAmount, string SyncStatus);
/// <param name="AdjustmentAmount">Sum of the manager's discounts (negative) and markups (positive) across all units.</param>
/// <param name="SyncError">Why 1C refused the order or why the last delivery attempt failed (platform spec 006, R-012).</param>
/// <param name="SyncAttempts">Delivery attempts since the order was created or last retried by a manager.</param>
/// <param name="SyncNextAttemptAtUtc">When the outbox sends the order next; null once 1C answered or delivery gave up.</param>
/// <param name="SiteOrderId">The site order this order was made from (spec sales/009, R-015); null for a manager's order.</param>
/// <param name="SiteOrderNumber">That site order's number, as the site and Telegram show it.</param>
/// <param name="Currency">«UAH» or «USD»: the currency of the order's amounts (spec sales/010).</param>
/// <param name="CheckoutId">The workspace checkout that made the order; null for older orders, site orders, and «createAdminOrder».</param>
public sealed record WorkspaceOrderListItem(long OrderId, string OrderNumber, string CounterpartyId, string CounterpartyName, DateTimeOffset CreatedAtUtc, int LineCount, decimal TotalAmount, string SyncStatus, decimal AdjustmentAmount,
    string? SyncError, int SyncAttempts, DateTimeOffset? SyncLastAttemptAtUtc, DateTimeOffset? SyncNextAttemptAtUtc,
    Guid? SiteOrderId, string? SiteOrderNumber, string Currency, Guid? CheckoutId);
/// <param name="SyncError">See <see cref="WorkspaceOrderListItem"/>.</param>
/// <param name="SiteOrderId">See <see cref="WorkspaceOrderListItem"/>.</param>
/// <param name="DeliveryDate">The delivery day chosen at checkout; null when none was (spec sales/011 R-01).</param>
/// <param name="LinkedOrders">The other orders of the same checkout (spec sales/010 R-04); empty when there are none.</param>
public sealed record WorkspaceOrderDetail(long OrderId, string OrderNumber, string CounterpartyId, string CounterpartyName, DateTimeOffset CreatedAtUtc, string? Comment, IReadOnlyList<WorkspaceStoredLine> Lines, decimal TotalAmount, string SyncStatus, string? OneCDocumentNumber,
    string? SyncError, int SyncAttempts, DateTimeOffset? SyncLastAttemptAtUtc, DateTimeOffset? SyncNextAttemptAtUtc,
    Guid? SiteOrderId, string? SiteOrderNumber, string Currency, Guid? CheckoutId, IReadOnlyList<WorkspaceLinkedOrder> LinkedOrders,
    DateOnly? DeliveryDate);
public sealed record WorkspaceStoredLine(string ProductId, string ProductName, int Quantity, decimal Amount, decimal PriceAdjustment);
/// <summary>Another order of the same checkout, in its own currency.</summary>
public sealed record WorkspaceLinkedOrder(long OrderId, string OrderNumber, string Currency);
