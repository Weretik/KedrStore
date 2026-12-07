using Sales.Application.Abstractions.Orders.Sync;
using System.Reflection;
using Ardalis.Result;
using Sales.Application.Abstractions.Catalog;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Abstractions.Persistence;
using Sales.Application.Features.Orders.Commands.CreateOrder;
using Sales.Domain.Orders;
using Sales.Domain.Orders.ValueObjects;
namespace UnitTests.Sales.Application.Orders;

public sealed class CreateOrderCommandHandlerTests
{
    private static readonly CreateOrderCommand Command = new(
        new CreateOrderRequest("counterparty", "Note", [new CreateOrderLineRequest("101", 2, 50m)]),
        Guid.Parse("14dc9a1b-97d0-49dd-97e8-b69bcd467094"));

    [Fact]
    public void Validator_RejectsInvalidPayload()
    {
        var result = new CreateOrderValidator().Validate(new CreateOrderCommand(
            new CreateOrderRequest("", null, []), Guid.Empty));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Handle_PersistsPendingOrder_WhenRequestIsValid()
    {
        var store = new Store();
        var result = await CreateHandler(store).Handle(Command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value.OrderId);
        Assert.Equal($"SO-{store.PersistedOrder!.CreatedAt:yyyyMMdd}-42", result.Value.OrderNumber);
        Assert.Equal(store.PersistedOrder.OrderNumber, result.Value.OrderNumber);
        Assert.Matches("^SO-[0-9]{8}-[0-9]+$", result.Value.OrderNumber);
        Assert.False(result.Value.OrderNumber.StartsWith("P", StringComparison.Ordinal));
        Assert.Equal(OneCOrderSyncStatus.Pending, result.Value.SyncStatus);
        Assert.True(store.Persisted);
    }

    [Fact]
    public async Task Handle_ReturnsNotFound_WhenCounterpartyIsUnknown()
    {
        var store = new Store { CounterpartyExists = false };
        var result = await CreateHandler(store).Handle(Command, CancellationToken.None);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.False(store.Persisted);
    }

    [Fact]
    public async Task Handle_ReturnsConflict_ForDifferentIdempotencyPayload()
    {
        var store = new Store { Existing = new CreateOrderIdempotencyRecord("create-admin-order", Command.IdempotencyKey.ToString("D"),
            "4A8A1537D7C1A11C81A09682956D124B331534DFB1A2DBEC1572F0A640B624CC", OrderId.Create(7), "SO-20260902-0007", OneCOrderSyncStatus.Pending, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(24)) };
        var result = await CreateHandler(store).Handle(Command, CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.False(store.Persisted);
    }

    [Fact]
    public async Task Handle_ReturnsOriginalResult_ForMatchingIdempotencyKey()
    {
        var store = new Store();
        var handler = CreateHandler(store);
        var initial = await handler.Handle(Command, CancellationToken.None);
        store.Existing = store.LastIdempotency;

        var replay = await handler.Handle(Command, CancellationToken.None);

        Assert.True(initial.IsSuccess);
        Assert.True(replay.IsSuccess);
        Assert.Equal(initial.Value, replay.Value);
        Assert.False(initial.Value.OrderNumber.StartsWith("P", StringComparison.Ordinal));
        Assert.False(replay.Value.OrderNumber.StartsWith("P", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_PropagatesPersistenceFailure()
    {
        var store = new Store { ThrowOnPersist = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateHandler(store).Handle(Command, CancellationToken.None).AsTask());
    }

    private static CreateOrderHandler CreateHandler(Store store) => new(store, new ProductReader(), new NumberGenerator());

    private sealed class NumberGenerator : IOrderNumberGenerator
    {
        public Task<string> GenerateAsync(DateTimeOffset createdAtUtc, CancellationToken cancellationToken)
            => Task.FromResult("P761a150f609e44eaad6ae75f087860c");
    }

    private sealed class ProductReader : IOrderProductReader
    {
        public Task<IReadOnlyDictionary<string, OrderProductSnapshot>> GetByIdsAsync(IReadOnlyCollection<string> productIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<string, OrderProductSnapshot>>(new Dictionary<string, OrderProductSnapshot> { ["101"] = new("101", "Door") });
    }

    private sealed class Store : IOrderCreationStore
    {
        public bool CounterpartyExists { get; init; } = true;
        public bool ThrowOnPersist { get; init; }
        public bool Persisted { get; private set; }
        public Order? PersistedOrder { get; private set; }
        public CreateOrderIdempotencyRecord? Existing { get; set; }
        public CreateOrderIdempotencyRecord? LastIdempotency { get; private set; }
        public Task<bool> CounterpartyExistsAsync(string counterpartyId, CancellationToken cancellationToken) => Task.FromResult(CounterpartyExists);
        public Task<CreateOrderIdempotencyRecord?> FindIdempotencyRecordAsync(string operation, string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult(Existing);
        public Task<bool> PersistAsync(IReadOnlyList<Order> orders, Func<OrderId, CreateOrderIdempotencyRecord> idempotencyRecordFactory, CancellationToken cancellationToken)
        {
            var order = Assert.Single(orders);
            if (ThrowOnPersist)
                throw new InvalidOperationException("Simulated transaction failure.");

            typeof(Order).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)!.SetValue(order, OrderId.Create(42));
            order.AssignOrderNumber($"SO-{order.CreatedAt:yyyyMMdd}-{order.Id.Value}");
            LastIdempotency = idempotencyRecordFactory(order.Id);
            PersistedOrder = order;
            Persisted = true;
            return Task.FromResult(true);
        }

        public Task AddFromOutboxAsync(Order order, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
