using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Infrastructure.Outbox.Persistence;
using Catalog.Contracts.Sales;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.Application.Abstractions.Workspace;
using Sales.Application.Abstractions.Workspace.Orders;
using Sales.Application.Abstractions.Workspace.Pricing;
using Sales.Domain.Customers;
using Sales.Infrastructure.DependencyInjection;

namespace IntegrationTests.Sales.Persistence.Workspace;

/// <summary>
/// Spec sales/010 SC-03…SC-06 on PostgreSQL: a checkout with hryvnia and dollar lines makes two orders in one
/// transaction, each with its own 1C message and marks; a repeat returns both; reads link them.
/// </summary>
[Collection(SalesPostgresCollection.Name)]
public sealed class WorkspaceCheckoutSplitPostgresTests(SalesPostgresFixture postgres)
{
    private const string CustomerId = "split-cp";

    [SkippableFact]
    public async Task AMixedCheckout_MakesOneOrderPerCurrency_HryvniasFirst()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using var provider = Provider();

        var (created, replay, conflict) = await CreateAsync(provider, Guid.NewGuid(), Mixed, "Терміново");

        Assert.False(replay);
        Assert.Null(conflict);
        Assert.Equal([("UAH", 200m), ("USD", 25m)], created.Orders.Select(order => (order.Currency, order.TotalAmount)));
        Assert.Equal((created.Orders[0].OrderId, created.Orders[0].OrderNumber), (created.OrderId, created.OrderNumber));
        Assert.NotNull(created.CheckoutId);

        await using var db = postgres.CreateContext();
        var orders = await db.Orders.AsNoTracking().Include(order => order.Lines)
            .Where(order => order.CheckoutId == created.CheckoutId).OrderBy(order => order.Id).ToListAsync();
        Assert.Equal([["101"], ["105"]], orders.Select(order => order.Lines.Select(line => line.ProductId.ToString()).ToArray()));
        Assert.Equal($"Терміново · Гривнева заявка · пара: {orders[1].OrderNumber}", orders[0].Comment);
        Assert.Equal($"Терміново · Доларова заявка · пара: {orders[0].OrderNumber}", orders[1].Comment);
        var messageIds = orders.Select(order => order.OneCMessageId).ToArray();
        Assert.Equal(2, await db.Set<OutboxMessage>().CountAsync(message => messageIds.Contains(message.Id)));
    }

    [SkippableFact]
    public async Task ARepeat_ReturnsEveryOrderOfTheCheckout_AndOtherDataIsAConflict()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using var provider = Provider();
        var key = Guid.NewGuid();
        var (first, _, _) = await CreateAsync(provider, key, Mixed, null);

        var (repeat, replay, _) = await CreateAsync(provider, key, Mixed, null);
        var (_, _, conflict) = await CreateAsync(provider, key, Mixed, "інший коментар");

        Assert.True(replay);
        Assert.Equal(first.Orders.Select(order => order.OrderId), repeat.Orders.Select(order => order.OrderId));
        Assert.Equal(first.CheckoutId, repeat.CheckoutId);
        Assert.Equal("idempotency_conflict", conflict?.Code);
        await using var db = postgres.CreateContext();
        Assert.Equal(2, await db.Orders.CountAsync(order => order.CounterpartyId == CounterpartyId.FromStorage(CustomerId)));
    }

    [SkippableFact]
    public async Task TwoParallelRequestsWithOneKey_MakeOneCheckout()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using var provider = Provider();
        var key = Guid.NewGuid();

        var results = await Task.WhenAll(CreateAsync(provider, key, Mixed, null), CreateAsync(provider, key, Mixed, null));

        Assert.Equal(results[0].Order.Orders.Select(order => order.OrderId), results[1].Order.Orders.Select(order => order.OrderId));
        await using var db = postgres.CreateContext();
        Assert.Equal(2, await db.Orders.CountAsync(order => order.CounterpartyId == CounterpartyId.FromStorage(CustomerId)));
    }

    [SkippableFact]
    public async Task ASingleCurrencyCheckout_MakesOneOrderWithoutAPair_AndReadsLinkTheSplitOnes()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using var provider = Provider();

        var (single, _, _) = await CreateAsync(provider, Guid.NewGuid(), [new WorkspaceInputLine("105", 1)], null);
        var (mixed, _, _) = await CreateAsync(provider, Guid.NewGuid(), Mixed, null);

        var only = Assert.Single(single.Orders);
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<IWorkspaceOrderReader>();
        var singleDetail = await reader.GetOrderAsync(only.OrderId, CancellationToken.None);
        var dollarDetail = await reader.GetOrderAsync(mixed.Orders[1].OrderId, CancellationToken.None);
        var list = await reader.GetOrdersAsync(null, CustomerId, null, null, "-createdAt", 1, 20, CancellationToken.None);

        Assert.Equal(("USD", "Доларова заявка"), (singleDetail!.Currency, singleDetail.Comment));
        Assert.Empty(singleDetail.LinkedOrders);
        Assert.Equal([new WorkspaceLinkedOrder(mixed.Orders[0].OrderId, mixed.Orders[0].OrderNumber, "UAH")],
            dollarDetail!.LinkedOrders);
        Assert.Equal(["USD", "UAH", "USD"], list.Value.Select(order => order.Currency));
        Assert.Equal(mixed.CheckoutId, list.Value[0].CheckoutId);
    }

    /// <summary>Spec sales/011, SC-01 and SC-04.</summary>
    [SkippableFact]
    public async Task ADeliveryDate_IsKeptOnEveryOrderOfTheCheckout_AndIsPartOfTheRequest()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using var provider = Provider();
        var key = Guid.NewGuid();
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);

        var (created, _, _) = await CreateAsync(provider, key, Mixed, null, day);
        var (_, replay, _) = await CreateAsync(provider, key, Mixed, null, day);
        var (_, _, conflict) = await CreateAsync(provider, key, Mixed, null, day.AddDays(1));

        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<IWorkspaceOrderReader>();
        foreach (var order in created.Orders)
            Assert.Equal(day, (await reader.GetOrderAsync(order.OrderId, CancellationToken.None))!.DeliveryDate);
        Assert.Equal(2, created.Orders.Count);
        Assert.True(replay);
        Assert.Equal("idempotency_conflict", conflict?.Code);
    }

    private static readonly WorkspaceInputLine[] Mixed = [new("105", 2), new("101", 2)];

    private async Task<(WorkspaceCreatedOrder Order, bool Replay, WorkspaceOrderConflict? Conflict)> CreateAsync(
        ServiceProvider provider, Guid key, IReadOnlyList<WorkspaceInputLine> lines, string? comment,
        DateOnly? deliveryDate = null)
    {
        await using var scope = provider.CreateAsyncScope();
        var quote = (await scope.ServiceProvider.GetRequiredService<IWorkspacePricing>()
            .QuoteAsync(new WorkspaceQuoteRequest(CustomerId, lines), CancellationToken.None)).Value;
        var created = await scope.ServiceProvider.GetRequiredService<IWorkspaceOrderCreator>().CreateOrderAsync(
            new WorkspaceCreateOrderRequest(CustomerId, lines, quote.QuoteFingerprint, comment, deliveryDate), key, CancellationToken.None);
        return created.Value;
    }

    private ServiceProvider Provider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = postgres.ConnectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSalesInfrastructure(configuration, includeCatalogReadServices: false);
        services.AddSingleton<ICatalogSalesReader, Catalog>();
        return services.BuildServiceProvider();
    }

    private async Task SeedAsync()
    {
        await using var db = postgres.CreateContext();
        await db.OrderDrafts.ExecuteDeleteAsync();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OrderSyncRetryAudits\"");
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OrderIdempotencyRecords\"");
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OutboxMessages\"");
        await db.Orders.ExecuteDeleteAsync();
        await db.CounterpartyCategoryPriceTypes.ExecuteDeleteAsync();
        await db.Counterparties.IgnoreQueryFilters().ExecuteDeleteAsync();
        var now = DateTimeOffset.UtcNow;
        // Hardware (category 10) in hryvnias by the rule, the rest in dollars by the default price type.
        db.Counterparties.Add(Counterparty.Create(CustomerId, UserId.FromStorage(Guid.NewGuid()), "Змішаний клієнт",
            "split@example.com", null, PriceTypeId.FromStorage(Catalog.DollarType), now).Value);
        db.CounterpartyCategoryPriceTypes.Add(CounterpartyCategoryPriceType.Create(CustomerId,
            ProductCategoryId.FromStorage(10), PriceTypeId.FromStorage(Catalog.HryvniaType)).Value);
        await db.SaveChangesAsync();
    }

    /// <summary>Catalog as the Sales checkout sees it through its contract.</summary>
    private sealed class Catalog : ICatalogSalesReader
    {
        public const int HryvniaType = 2;
        public const int DollarType = 4;

        public Task<IReadOnlyList<SalesProduct>> GetProductsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<SalesProduct>>(
                [.. new[] { new SalesProduct(101, "Ручка", 10, 50), new SalesProduct(105, "Замок", 20, 50) }
                    .Where(product => productIds.Contains(product.Id))]);

        public Task<IReadOnlyDictionary<int, int?>> GetCategoryParentsAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<int, int?>>(new Dictionary<int, int?> { [10] = null, [20] = null });

        public Task<IReadOnlyList<SalesProductPrice>> GetPricesAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<SalesProductPrice>>(
                [new SalesProductPrice(101, HryvniaType, 100m, "UAH"), new SalesProductPrice(105, DollarType, 12.5m, "USD")]);

        public Task<IReadOnlyList<SalesPriceType>> GetPriceTypesAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<SalesPriceType>>(
                [new SalesPriceType(HryvniaType, "ОПТ ГРН", "UAH"), new SalesPriceType(DollarType, "*ОПТ $", "USD")]);

        public Task<string?> GetRetailPriceCurrencyAsync(CancellationToken cancellationToken) => Task.FromResult<string?>("UAH");
    }
}
