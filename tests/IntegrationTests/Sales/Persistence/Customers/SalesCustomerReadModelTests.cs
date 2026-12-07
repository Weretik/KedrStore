using BuildingBlocks.Domain.Identifiers;
using Catalog.Contracts.Reference;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.Application.Abstractions.Customers;
using Sales.Application.Features.Customers.Queries.GetCustomerById;
using Sales.Application.Features.Customers.Queries.GetCustomerList;
using Sales.Domain.Customers;
using Sales.Infrastructure.DependencyInjection;
namespace IntegrationTests.Sales.Persistence.Customers;

[Collection(SalesPostgresCollection.Name)]
public sealed class SalesCustomerReadModelTests(SalesPostgresFixture postgres)
{
    [SkippableFact]
    public async Task GetListAsync_ReturnsOnlyActiveCustomersOrderedByNameAndId()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 9, 10, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomerAsync("customer-b", "Bravo", now);
        await SeedCustomerAsync("customer-a2", "Alpha", now);
        await SeedCustomerAsync("customer-a1", "Alpha", now);
        await SeedCustomerAsync("customer-deleted", "Deleted", now, deleted: true);

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICustomerReadService>();

        var result = await reader.GetListAsync(
            new CustomerListRequest { Page = 1, PageSize = 20 },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.PagedInfo.TotalRecords);
        Assert.Equal(
            ["customer-a1", "customer-a2", "customer-b"],
            result.Value.Value.Select(customer => customer.CounterpartyId));
        Assert.DoesNotContain(typeof(CustomerListItemDto).GetProperties(), property =>
            property.Name is "Email" or "IdentityUserId" or "IsDeleted");
        Assert.Empty(scope.ServiceProvider.GetRequiredService<global::Sales.Infrastructure.Persistence.SalesDbContext>()
            .ChangeTracker.Entries());
    }

    [SkippableFact]
    public async Task GetListAsync_AppliesPagingAndReturnsEmptyPagePastTheEnd()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 9, 10, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomersAsync(125, now);

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICustomerReadService>();

        var page = await reader.GetListAsync(
            new CustomerListRequest { Page = 3, PageSize = 50 },
            CancellationToken.None);
        var pagePastEnd = await reader.GetListAsync(
            new CustomerListRequest { Page = 4, PageSize = 50 },
            CancellationToken.None);

        Assert.True(page.IsSuccess);
        Assert.Equal(125, page.Value.PagedInfo.TotalRecords);
        Assert.Equal(3, page.Value.PagedInfo.TotalPages);
        Assert.Equal(25, page.Value.Value.Count);
        Assert.Equal("customer-read-100", page.Value.Value[0].CounterpartyId);
        Assert.True(pagePastEnd.IsSuccess);
        Assert.Empty(pagePastEnd.Value.Value);
    }

    [SkippableFact]
    public async Task GetListAsync_FiltersEntireSetBeforeCountingAndPaging()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 9, 10, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomerAsync("match-2", "Alpha Two", now, phone: "+38022");
        await SeedCustomerAsync("match-1", "Alpha One", now, phone: "+38011");
        await SeedCustomerAsync("other", "Bravo", now, phone: "+38033");
        await SeedCustomerAsync("deleted-match", "Alpha Deleted", now, deleted: true, phone: "+38044");

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICustomerReadService>();

        var page = await reader.GetListAsync(
            new CustomerListRequest
            {
                SearchTerm = "ALPHA", CounterpartyId = "match", Name = "alpha", Phone = "+380", Sort = "-name", Page = 2,
                PageSize = 1
            },
            CancellationToken.None);

        Assert.True(page.IsSuccess);
        Assert.Equal(2, page.Value.PagedInfo.TotalRecords);
        Assert.Equal(2, page.Value.PagedInfo.TotalPages);
        Assert.Equal(["match-1"], page.Value.Value.Select(customer => customer.CounterpartyId));
    }

    /// <summary>Database rules 2.1: every word must match some field, in any order and case, and 50% is literal.</summary>
    [SkippableFact]
    public async Task GetListAsync_SearchMatchesEveryWordInAnyField()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomerAsync("k-1", "ТОВ Кедр Фурнітура", now, phone: "+380501112233");
        await SeedCustomerAsync("k-2", "Кедр Двері", now, phone: "+380509998877");
        await SeedCustomerAsync("k-3", "Знижка 50% Фурнітура", now, phone: "+380671234567");

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICustomerReadService>();
        async Task<string[]> FindAsync(string search) => (await reader.GetListAsync(
                new CustomerListRequest { SearchTerm = search, Page = 1, PageSize = 10 }, CancellationToken.None))
            .Value.Value.Select(customer => customer.CounterpartyId).Order().ToArray();

        Assert.Equal(["k-1"], await FindAsync("фурн кедр"));
        Assert.Equal(["k-1", "k-2"], await FindAsync("КЕДР 050"));
        Assert.Equal(["k-3"], await FindAsync("50%"));
    }

    [SkippableFact]
    public async Task GetByIdAsync_ReturnsActiveCustomerAndOrderedCategoryPriceTypes()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 9, 10, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomerAsync("customer-detail", "Customer detail", now, phone: null);
        await using (var db = postgres.CreateContext())
        {
            db.CounterpartyCategoryPriceTypes.AddRange(
                CounterpartyCategoryPriceType.Create("customer-detail", ProductCategoryId.FromStorage(20), PriceTypeId.FromStorage(202)).Value,
                CounterpartyCategoryPriceType.Create("customer-detail", ProductCategoryId.FromStorage(10), PriceTypeId.FromStorage(101)).Value);
            await db.SaveChangesAsync();
        }

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICustomerReadService>()
            .GetByIdAsync("customer-detail", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("customer-detail", result.Value.CounterpartyId);
        Assert.Equal("Customer detail", result.Value.Name);
        Assert.Null(result.Value.Phone);
        Assert.Equal("customer-detail@example.com", result.Value.Email);
        Assert.Equal(1, result.Value.DefaultPriceTypeId);
        Assert.Equal([10, 20], result.Value.CategoryPriceTypes.Select(rule => rule.CategoryId));
        Assert.Equal([101, 202], result.Value.CategoryPriceTypes.Select(rule => rule.PriceTypeId));
        Assert.Equal("Роздрібна", result.Value.DefaultPriceTypeName);
        Assert.Equal(["Категорія 10", "Категорія 20"], result.Value.CategoryPriceTypes.Select(rule => rule.CategoryName));
        Assert.Equal(["Тип 101", "Тип 202"], result.Value.CategoryPriceTypes.Select(rule => rule.PriceTypeName));
        Assert.DoesNotContain(typeof(CustomerDetailDto).GetProperties(), property =>
            property.Name is "IdentityUserId" or "IsDeleted" or "CreatedAt" or "UpdatedAt" or "Orders");
        Assert.Empty(scope.ServiceProvider.GetRequiredService<global::Sales.Infrastructure.Persistence.SalesDbContext>()
            .ChangeTracker.Entries());
    }

    [SkippableFact]
    public async Task GetByIdAsync_ReturnsNotFoundForUnknownAndSoftDeletedCustomers()
    {
        postgres.SkipIfUnavailable();
        await ResetDatabaseAsync();
        var now = new DateTimeOffset(2026, 9, 10, 10, 0, 0, TimeSpan.Zero);
        await SeedCustomerAsync("customer-deleted", "Deleted", now, deleted: true);

        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICustomerReadService>();

        var unknown = await reader.GetByIdAsync("customer-unknown", CancellationToken.None);
        var deleted = await reader.GetByIdAsync("customer-deleted", CancellationToken.None);

        Assert.Equal(Ardalis.Result.ResultStatus.NotFound, unknown.Status);
        Assert.Equal(Ardalis.Result.ResultStatus.NotFound, deleted.Status);
    }

    private ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = postgres.ConnectionString
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSalesInfrastructure(configuration, includeCatalogReadServices: false);
        services.AddSingleton<ICatalogReferenceDataReader, TestCatalogReferenceDataReader>();
        return services.BuildServiceProvider();
    }

    private sealed class TestCatalogReferenceDataReader : ICatalogReferenceDataReader
    {
        public Task<HashSet<int>> GetExistingCategoryIdsAsync(IReadOnlyCollection<int> categoryIds, CancellationToken cancellationToken)
            => Task.FromResult(categoryIds.ToHashSet());

        public Task<HashSet<int>> GetExistingPriceTypeIdsAsync(IReadOnlyCollection<int> priceTypeIds, CancellationToken cancellationToken)
            => Task.FromResult(priceTypeIds.ToHashSet());

        public Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(
            IReadOnlyCollection<int> categoryIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<int, string>>(
                categoryIds.ToDictionary(id => id, id => $"Категорія {id}"));

        public Task<IReadOnlyDictionary<int, CatalogPriceTypeReference>> GetPriceTypesAsync(
            IReadOnlyCollection<int> priceTypeIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<int, CatalogPriceTypeReference>>(
                priceTypeIds.ToDictionary(id => id,
                    id => new CatalogPriceTypeReference(id, id == 1 ? "Роздрібна" : $"Тип {id}", "UAH")));
    }

    private async Task ResetDatabaseAsync()
    {
        await using var db = postgres.CreateContext();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OrderSyncRetryAudits\"");
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OrderIdempotencyRecords\"");
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sales.\"OutboxMessages\"");
        await db.Orders.ExecuteDeleteAsync();
        await db.CounterpartyCategoryPriceTypes.ExecuteDeleteAsync();
        await db.OrderDrafts.ExecuteDeleteAsync();
        await db.Counterparties.IgnoreQueryFilters().ExecuteDeleteAsync();
    }

    private async Task SeedCustomerAsync(
        string id,
        string name,
        DateTimeOffset now,
        bool deleted = false,
        string? phone = "+380000000000")
    {
        await using var db = postgres.CreateContext();
        var customer = Counterparty.Create(
            id,
            UserId.FromStorage(Guid.NewGuid()),
            name,
            $"{id}@example.com",
            phone,
            PriceTypeId.FromStorage(1),
            now).Value;
        if (deleted)
            customer.MarkAsDeleted(now.AddMinutes(1));

        db.Counterparties.Add(customer);
        await db.SaveChangesAsync();
    }

    private async Task SeedCustomersAsync(int count, DateTimeOffset now)
    {
        await using var db = postgres.CreateContext();
        for (var index = 0; index < count; index++)
        {
            var id = $"customer-read-{index:D3}";
            db.Counterparties.Add(Counterparty.Create(
                id,
                UserId.FromStorage(Guid.NewGuid()),
                $"Customer {index:D3}",
                $"{id}@example.com",
                null,
                PriceTypeId.FromStorage(1),
                now).Value);
        }

        await db.SaveChangesAsync();
    }
}
