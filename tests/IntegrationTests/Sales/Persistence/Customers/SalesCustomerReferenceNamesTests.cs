using BuildingBlocks.Domain.Identifiers;
using Catalog.Contracts.Reference;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sales.Application.Abstractions.Customers;
using Sales.Domain.Customers;
using Sales.Infrastructure.Persistence;
using Sales.Infrastructure.DependencyInjection;

namespace IntegrationTests.Sales.Persistence.Customers;

/// <summary>
/// Reference names on the in-memory provider. The list search runs ILIKE, which needs PostgreSQL, so it is covered in
/// <see cref="SalesCustomerReadModelTests"/>.
/// </summary>
public sealed class SalesCustomerReferenceNamesTests
{
    [Fact]
    public async Task CustomerRead_ResolvesReferenceNames()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Host=localhost;Database=unused"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSalesInfrastructure(configuration, includeCatalogReadServices: false);
        services.RemoveAll<SalesDbContext>();
        services.RemoveAll<DbContextOptions<SalesDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<SalesDbContext>>();
        services.AddDbContext<SalesDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        var catalog = new RecordingCatalogReferences();
        services.AddSingleton<ICatalogReferenceDataReader>(catalog);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalesDbContext>();
        var now = DateTimeOffset.UtcNow;
        db.Counterparties.Add(Counterparty.Create("customer-1", UserId.FromStorage(Guid.NewGuid()), "Клієнт", "test@example.com", null, PriceTypeId.FromStorage(1), now).Value);
        db.Counterparties.AddRange(
            Counterparty.Create("match-2", UserId.FromStorage(Guid.NewGuid()), "Alpha Two", "two@example.com", "+38022", PriceTypeId.FromStorage(1), now).Value,
            Counterparty.Create("match-1", UserId.FromStorage(Guid.NewGuid()), "Alpha One", "one@example.com", "+38011", PriceTypeId.FromStorage(1), now).Value,
            Counterparty.Create("other", UserId.FromStorage(Guid.NewGuid()), "Bravo", "other@example.com", "+38033", PriceTypeId.FromStorage(1), now).Value);
        db.CounterpartyCategoryPriceTypes.AddRange(
            CounterpartyCategoryPriceType.Create("customer-1", ProductCategoryId.FromStorage(5513), PriceTypeId.FromStorage(7)).Value,
            CounterpartyCategoryPriceType.Create("customer-1", ProductCategoryId.FromStorage(9999), PriceTypeId.FromStorage(99)).Value);
        await db.SaveChangesAsync();

        var result = await scope.ServiceProvider.GetRequiredService<ICustomerReadService>()
            .GetByIdAsync("customer-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Роздрібна", result.Value.DefaultPriceTypeName);
        Assert.Equal("Замки", result.Value.CategoryPriceTypes[0].CategoryName);
        Assert.Equal("Оптова", result.Value.CategoryPriceTypes[0].PriceTypeName);
        // Spec sales/010 SC-09: the customer's price types carry their currencies.
        Assert.Equal(("UAH", "USD"), (result.Value.DefaultPriceTypeCurrency, result.Value.CategoryPriceTypes[0].PriceTypeCurrency));
        Assert.Null(result.Value.CategoryPriceTypes[1].PriceTypeCurrency);
        Assert.Equal(9999, result.Value.CategoryPriceTypes[1].CategoryId);
        Assert.Null(result.Value.CategoryPriceTypes[1].CategoryName);
        Assert.Null(result.Value.CategoryPriceTypes[1].PriceTypeName);
        Assert.Equal(1, catalog.CategoryLookupCount);
        Assert.Equal(1, catalog.PriceTypeLookupCount);

    }

    private sealed class RecordingCatalogReferences : ICatalogReferenceDataReader
    {
        public int CategoryLookupCount { get; private set; }
        public int PriceTypeLookupCount { get; private set; }

        public Task<HashSet<int>> GetExistingCategoryIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
            => Task.FromResult(ids.ToHashSet());

        public Task<HashSet<int>> GetExistingPriceTypeIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
            => Task.FromResult(ids.ToHashSet());

        public Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
        {
            CategoryLookupCount++;
            return Task.FromResult<IReadOnlyDictionary<int, string>>(new Dictionary<int, string> { [5513] = "Замки" });
        }

        public Task<IReadOnlyDictionary<int, CatalogPriceTypeReference>> GetPriceTypesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
        {
            PriceTypeLookupCount++;
            return Task.FromResult<IReadOnlyDictionary<int, CatalogPriceTypeReference>>(new Dictionary<int, CatalogPriceTypeReference>
            {
                [1] = new(1, "Роздрібна", "UAH"),
                [7] = new(7, "Оптова", "USD")
            });
        }
    }
}
