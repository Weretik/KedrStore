using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sales.Application.Abstractions.Catalog;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Features.Orders.Commands.CreateOrder;
using Sales.Domain.Orders;

namespace Sales.Application.Features.Orders.Commands.CreateOrder;

public sealed class CreateOrderHandler(
    IOrderCreationStore orderCreationStore,
    IOrderProductReader orderProductReader,
    IOrderNumberGenerator orderNumberGenerator)
    : ICommandHandler<CreateOrderCommand, Result<CreateOrderResult>>
{
    private const string Operation = "create-admin-order";

    public async ValueTask<Result<CreateOrderResult>> Handle(
        CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var requestHash = CalculateRequestHash(command.Request);
        var idempotencyKey = command.IdempotencyKey.ToString("D");
        var existing = await orderCreationStore.FindIdempotencyRecordAsync(Operation, idempotencyKey, cancellationToken);
        if (existing is not null)
            return Replay(existing, requestHash);

        if (!await orderCreationStore.CounterpartyExistsAsync(command.Request.CounterpartyId, cancellationToken))
            return Result.NotFound();

        var products = await orderProductReader.GetByIdsAsync(
            command.Request.Lines.Select(line => line.ProductId).Distinct(StringComparer.Ordinal).ToArray(),
            cancellationToken);
        if (products.Count != command.Request.Lines.Select(line => line.ProductId).Distinct(StringComparer.Ordinal).Count())
            return Result.Invalid(new ValidationError("lines", "Деяких товарів немає в каталозі."));

        var now = DateTimeOffset.UtcNow;
        var orderNumber = await orderNumberGenerator.GenerateAsync(now, cancellationToken);
        var lines = new List<OrderLine>(command.Request.Lines.Count);
        foreach (var line in command.Request.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
                return Result.Invalid(new ValidationError("lines", "Деяких товарів немає в каталозі."));
            var productId = ProductId.FromStorage(int.Parse(product.ProductId, CultureInfo.InvariantCulture));
            var created = OrderLine.Create(productId, product.Name, line.Quantity, line.Amount);
            if (created.IsFailure)
                return created.Error!.ToResult<CreateOrderResult>();
            lines.Add(created.Value);
        }

        var placed = Order.Create(orderNumber, command.Request.CounterpartyId, command.Request.Comment, lines, now);
        if (placed.IsFailure)
            return placed.Error!.ToResult<CreateOrderResult>();
        var order = placed.Value;

        var persisted = await orderCreationStore.PersistAsync(
            [order],
            orderId => new CreateOrderIdempotencyRecord(
                Operation, idempotencyKey, requestHash, orderId, order.OrderNumber, OneCOrderSyncStatus.Pending, now, now.AddHours(24)),
            cancellationToken);
        if (!persisted)
        {
            // A double submit saved the same key meanwhile: answer with that order (database rules 4).
            var winner = await orderCreationStore.FindIdempotencyRecordAsync(Operation, idempotencyKey, cancellationToken)
                         ?? throw new InvalidOperationException($"Idempotency key {idempotencyKey} is taken but not found.");
            return Replay(winner, requestHash);
        }

        return Result.Created(new CreateOrderResult(order.Id.Value, order.OrderNumber, OneCOrderSyncStatus.Pending));
    }

    private static Result<CreateOrderResult> Replay(CreateOrderIdempotencyRecord existing, string requestHash)
        => string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal)
            ? Result.Success(new CreateOrderResult(existing.OrderId.Value, existing.OrderNumber, existing.SyncStatus))
            : Result.Conflict();

    private static string CalculateRequestHash(CreateOrderRequest request)
    {
        var canonical = JsonSerializer.Serialize(new
        {
            counterpartyId = request.CounterpartyId.Trim(),
            comment = request.Comment?.Trim(),
            lines = request.Lines.Select(line => new { productId = line.ProductId.Trim(), line.Quantity, line.Amount })
        });

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
