using Sales.Domain.Orders.ValueObjects;

namespace Sales.Infrastructure.Orders;

/// <summary>The other orders of a workspace checkout (spec sales/010 R-04), for the order detail reads.</summary>
internal static class CheckoutLinkedOrders
{
    internal sealed record LinkedOrderRow(long OrderId, string OrderNumber, string Currency);

    /// <summary>Empty for an order without a checkout; <c>IX_Orders_CheckoutId</c> serves the lookup.</summary>
    internal static async Task<IReadOnlyList<LinkedOrderRow>> LinkedOrdersAsync(this SalesDbContext db, OrderId orderId,
        Guid? checkoutId, CancellationToken ct)
    {
        if (checkoutId is null)
            return [];
        var rows = await db.Orders.AsNoTracking()
            .Where(order => order.CheckoutId == checkoutId && order.Id != orderId)
            .OrderBy(order => order.Id)
            .Select(order => new { order.Id, order.OrderNumber, order.Currency })
            .ToListAsync(ct);
        return rows.Select(row => new LinkedOrderRow(row.Id.Value, row.OrderNumber, row.Currency.Value)).ToArray();
    }
}
