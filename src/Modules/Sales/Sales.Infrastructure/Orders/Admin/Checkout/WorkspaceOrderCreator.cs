using System.Globalization;
using System.Text.Json;
using BuildingBlocks.Domain.Monetary;
using Sales.Application.Abstractions.Persistence;
using Sales.Application.Features.OrderWorkspace.Shared;
using Sales.Domain.Orders;
using Sales.Domain.Orders.ValueObjects;
using static Sales.Infrastructure.Orders.WorkspaceIdempotency;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Abstractions.Workspace.Orders;
using Sales.Application.Abstractions.Workspace.Pricing;

namespace Sales.Infrastructure.Orders;

/// <summary>
/// Turns a confirmed quote into orders; the input passed the workspace validator. One checkout makes one order per
/// currency, hryvnias first, saved together with one idempotency record in one transaction (spec sales/010 R-04): 1C
/// takes an order's currency from its first line, so an order never mixes currencies.
/// </summary>
internal sealed class WorkspaceOrderCreator(SalesDbContext db, AdminWorkspacePricing pricing, IOrderCreationStore orderStore, IOrderNumberGenerator numberGenerator) : IWorkspaceOrderCreator
{
    private const string OrderOperation = "create-admin-workspace-order";

    public async Task<DomainResult<(WorkspaceCreatedOrder Order, bool Replay, WorkspaceOrderConflict? Conflict)>> CreateOrderAsync(
        WorkspaceCreateOrderRequest request, Guid idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var hash = Hash(JsonSerializer.Serialize(new
        {
            customer = request.CounterpartyId?.Trim(),
            lines = request.Lines?.Select(x => new { product = x.ProductId.Trim(), x.Quantity, adjustment = x.PriceAdjustment.ToString("0.00", CultureInfo.InvariantCulture) }).ToArray(),
            fingerprint = request.QuoteFingerprint,
            comment = request.Comment?.Trim()
        }) + DeliveryDateMark(request.DeliveryDate));
        var key = idempotencyKey.ToString("D");
        var existing = await orderStore.FindIdempotencyRecordAsync(OrderOperation, key, ct);
        if (existing is not null)
            return await ReplayAsync(existing, hash, ct);

        var quoted = await pricing.QuoteAsync(new WorkspaceQuoteRequest(request.CounterpartyId, request.Lines), ct);
        if (quoted.IsFailure)
            return quoted.Error!;
        var quote = quoted.Value;
        if (!string.Equals(quote.QuoteFingerprint, request.QuoteFingerprint, StringComparison.Ordinal))
            return (null!, false, new WorkspaceOrderConflict("quote_changed", quote));

        var now = DateTimeOffset.UtcNow;
        DeliveryDate? deliveryDate = null;
        if (request.DeliveryDate is { } day)
        {
            var promised = DeliveryDate.Create(day, WorkspaceDateRange.Today(now));
            if (promised.IsFailure)
                return promised.Error!;
            deliveryDate = promised.Value;
        }

        var checkoutId = Guid.CreateVersion7(now);
        var built = await BuildOrdersAsync(quote, request.Comment, deliveryDate, checkoutId, now, ct);
        if (built.IsFailure)
            return built.Error!;
        var orders = built.Value;
        var persisted = await orderStore.PersistAsync(orders,
            id => new CreateOrderIdempotencyRecord(OrderOperation, key, hash, id,
                orders[0].OrderNumber, OneCOrderSyncStatus.Pending, now, now.AddHours(24), checkoutId), ct);
        if (!persisted)
        {
            existing = await orderStore.FindIdempotencyRecordAsync(OrderOperation, key, ct)
                       ?? throw new InvalidOperationException($"Idempotency key {key} is taken but not found.");
            return await ReplayAsync(existing, hash, ct);
        }

        var created = orders.Select(order => new WorkspaceCheckoutOrder(order.Id.Value, order.OrderNumber,
                order.Currency.Value, order.Lines.Sum(line => line.Amount), OneCOrderSyncStatus.Pending.ToString()))
            .ToArray();
        return (Answer(checkoutId, created), false, null);
    }

    /// <summary>
    /// The date's part of the request hash. Nothing without a date, so a key saved before spec sales/011 (a mobile retry)
    /// still matches its request.
    /// </summary>
    private static string DeliveryDateMark(DateOnly? date)
        => date is { } day ? day.ToString("'|delivery='yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>One order per currency of the quote, hryvnias first, each with the lines of its currency.</summary>
    private async Task<DomainResult<IReadOnlyList<Order>>> BuildOrdersAsync(WorkspaceQuote quote, string? comment,
        DeliveryDate? deliveryDate, Guid checkoutId, DateTimeOffset now, CancellationToken ct)
    {
        var orders = new List<Order>(2);
        foreach (var group in quote.Lines.GroupBy(line => CurrencyCode.FromStorage(line.Currency))
                     .OrderBy(group => group.Key.SortOrder))
        {
            var lines = new List<OrderLine>(group.Count());
            foreach (var line in group)
            {
                var orderLine = OrderLine.Create(ProductId.FromStorage(int.Parse(line.ProductId, CultureInfo.InvariantCulture)),
                    line.ProductName, line.Quantity, line.LineAmount, line.PriceAdjustment);
                if (orderLine.IsFailure)
                    return orderLine.Error!;
                lines.Add(orderLine.Value);
            }

            var created = Order.CreateFromCheckout(await numberGenerator.GenerateAsync(now, ct), quote.CounterpartyId,
                comment, group.Key, checkoutId, lines, now, deliveryDate);
            if (created.IsFailure)
                return created.Error!;
            orders.Add(created.Value);
        }

        return orders;
    }

    /// <summary>The same key with the same data gets every order of its checkout; other data answers 409.</summary>
    private async Task<DomainResult<(WorkspaceCreatedOrder Order, bool Replay, WorkspaceOrderConflict? Conflict)>> ReplayAsync(
        CreateOrderIdempotencyRecord existing, string hash, CancellationToken ct)
    {
        if (existing.RequestHash != hash)
            return (null!, false, new WorkspaceOrderConflict("idempotency_conflict", null));

        var checkoutId = existing.CheckoutId;
        var rows = await db.OrdersWithOneCMessage()
            .Where(x => checkoutId != null ? x.Order.CheckoutId == checkoutId : x.Order.Id == existing.OrderId)
            .OrderBy(x => x.Order.Id)
            .Select(x => new
            {
                x.Order.Id, x.Order.OrderNumber, x.Order.Currency, Total = x.Order.Lines.Sum(line => line.Amount),
                x.Order.OneCDocumentNumber, x.Order.OneCRejection, x.Message
            })
            .ToListAsync(ct);
        var orders = rows
            .Select(row => new WorkspaceCheckoutOrder(row.Id.Value, row.OrderNumber, row.Currency.Value, row.Total,
                OrderOneCQueries.OneC(row.OneCDocumentNumber, row.OneCRejection, row.Message).Status.ToString()))
            .ToArray();
        return (Answer(checkoutId, orders), true, null);
    }

    private static WorkspaceCreatedOrder Answer(Guid? checkoutId, IReadOnlyList<WorkspaceCheckoutOrder> orders)
    {
        var first = orders[0];
        return new WorkspaceCreatedOrder(first.OrderId, first.OrderNumber, first.TotalAmount, first.SyncStatus,
            checkoutId, orders);
    }
}
