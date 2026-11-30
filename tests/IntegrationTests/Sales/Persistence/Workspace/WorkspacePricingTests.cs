using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Categories;
using Catalog.Domain.Categories.Content;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Slugs;
using Catalog.Domain.Attributes;
using Catalog.Domain.Groups;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using BuildingBlocks.Domain.Monetary;
using Sales.Application.Abstractions.Orders;
using Sales.Domain.Customers;
using Sales.Infrastructure.Persistence;
using Sales.Infrastructure.DependencyInjection;
using Sales.Application.Abstractions.Workspace.Pricing;
using Sales.Application.Abstractions.Workspace;
namespace IntegrationTests.Sales.Persistence.Workspace;

/// <summary>Customer prices and manager price adjustments in the admin order workspace.</summary>
public sealed class WorkspacePricingTests : IAsyncLifetime
{
    private const string CustomerId = "customer-1";
    private const int RetailType = 1;
    private const int DefaultType = 2;
    private const int LocksType = 3;
    private const int DollarType = 4;
    private const string MixedCustomerId = "customer-mixed";

    private ServiceProvider _provider = null!;
    private AsyncServiceScope _scope;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = "Host=localhost;Database=unused" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSalesInfrastructure(configuration, includeCatalogReadServices: false);
        services.RemoveAll<SalesDbContext>();
        services.RemoveAll<DbContextOptions<SalesDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<SalesDbContext>>();
        services.AddDbContext<SalesDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddDbContext<CatalogDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddScoped<IReadCatalogDbContext>(sp => sp.GetRequiredService<CatalogDbContext>());
        services.AddCatalogContracts();
        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateAsyncScope();

        var now = DateTimeOffset.UtcNow;
        var sales = _scope.ServiceProvider.GetRequiredService<SalesDbContext>();
        sales.Counterparties.Add(Counterparty.Create(CustomerId, UserId.FromStorage(Guid.NewGuid()), "Клієнт", "c@example.com", null, PriceTypeId.FromStorage(DefaultType), now).Value);
        // The rule sits on the parent "Locks" category; products live in its child and grandchild.
        sales.CounterpartyCategoryPriceTypes.Add(CounterpartyCategoryPriceType.Create(CustomerId, ProductCategoryId.FromStorage(10), PriceTypeId.FromStorage(LocksType)).Value);
        // Spec sales/010: this customer buys locks in hryvnias and everything else in dollars.
        sales.Counterparties.Add(Counterparty.Create(MixedCustomerId, UserId.FromStorage(Guid.NewGuid()), "Змішаний", "m@example.com", null, PriceTypeId.FromStorage(DollarType), now).Value);
        sales.CounterpartyCategoryPriceTypes.Add(CounterpartyCategoryPriceType.Create(MixedCustomerId, ProductCategoryId.FromStorage(10), PriceTypeId.FromStorage(DefaultType)).Value);
        await sales.SaveChangesAsync();

        var catalog = _scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        AddCategory(catalog, 10, null);
        AddCategory(catalog, 11, 10);
        AddCategory(catalog, 12, 11);
        AddCategory(catalog, 20, null);
        AddProduct(catalog, 101, 12, stock: 5, (RetailType, 300m), (DefaultType, 250m), (LocksType, 200m));
        AddProduct(catalog, 102, 20, stock: 5, (RetailType, 120m), (DefaultType, 100m), (LocksType, 90m));
        AddProduct(catalog, 103, 20, stock: 0, (RetailType, 80m), (DefaultType, 70m));
        AddProduct(catalog, 104, 20, stock: 5, (RetailType, 50m));
        AddProduct(catalog, 105, 20, stock: 5, (DollarType, 12.5m));
        foreach (var type in new[] { RetailType, DefaultType, LocksType })
            catalog.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(type), $"Тип {type}"));
        catalog.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(DollarType), "*ОПТ $"));
        await catalog.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }

    private IWorkspacePricing Pricing => _scope.ServiceProvider.GetRequiredService<IWorkspacePricing>();

    [Fact]
    public async Task Quote_UsesCategoryRuleForSubcategories_AndDefaultTypeElsewhere()
    {
        var quote = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(CustomerId,
            [new WorkspaceInputLine("101", 2), new WorkspaceInputLine("102", 1)]), CancellationToken.None)).Value;

        Assert.Equal([200m, 100m], quote.Lines.Select(x => x.UnitPrice));
        Assert.Equal(500m, quote.TotalAmount);
    }

    [Fact]
    public async Task Quote_AppliesPerUnitDiscountAndMarkup()
    {
        var quote = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(CustomerId,
            [new WorkspaceInputLine("101", 2, -50m), new WorkspaceInputLine("102", 3, 10.5m)]), CancellationToken.None)).Value;

        var discounted = quote.Lines[0];
        Assert.Equal((200m, -50m, 150m, 300m),
            (discounted.BaseUnitPrice, discounted.PriceAdjustment, discounted.UnitPrice, discounted.LineAmount));
        Assert.Equal(331.5m, quote.Lines[1].LineAmount);
        Assert.Equal(631.5m, quote.TotalAmount);
    }

    [Fact]
    public async Task Quote_ChangesFingerprintWhenAdjustmentChanges()
    {
        var plain = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(CustomerId, [new WorkspaceInputLine("101", 1)]), CancellationToken.None)).Value;
        var same = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(CustomerId, [new WorkspaceInputLine("101", 1, 0.00m)]), CancellationToken.None)).Value;
        var discounted = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(CustomerId, [new WorkspaceInputLine("101", 1, -1m)]), CancellationToken.None)).Value;

        Assert.Equal(plain.QuoteFingerprint, same.QuoteFingerprint);
        Assert.NotEqual(plain.QuoteFingerprint, discounted.QuoteFingerprint);
    }

    [Theory]
    [InlineData(-199.01)]
    [InlineData(-200.01)]
    public async Task Quote_RejectsADiscountBelowOneHryvnia(double adjustment)
    {
        var result = await Pricing.QuoteAsync(
            new WorkspaceQuoteRequest(CustomerId, [new WorkspaceInputLine("101", 1, (decimal)adjustment)]), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("price_below_minimum", result.Error!.Code);
    }

    [Fact]
    public async Task Quote_AllowsADiscountDownToOneHryvnia()
    {
        var quote = (await Pricing.QuoteAsync(
            new WorkspaceQuoteRequest(CustomerId, [new WorkspaceInputLine("101", 2, -199m)]), CancellationToken.None)).Value;

        Assert.Equal(1m, quote.Lines[0].UnitPrice);
        Assert.Equal(2m, quote.TotalAmount);
    }

    [Fact]
    public async Task CustomerPrices_ReturnPricesRegardlessOfStock_AndNullWhenMissing()
    {
        var result = (await Pricing.GetCustomerPricesAsync(
            new WorkspaceCustomerPricesRequest(CustomerId, ["101", "103", "104", "999"]), CancellationToken.None)).Value;

        Assert.Equal([("101", 200m), ("103", 70m), ("104", (decimal?)null), ("999", null)],
            result.Prices.Select(x => (x.ProductId, x.UnitPrice)));
    }

    [Fact]
    public async Task CustomerPrices_RejectAnUnknownCustomer()
    {
        var result = await Pricing.GetCustomerPricesAsync(
            new WorkspaceCustomerPricesRequest("missing", ["101"]), CancellationToken.None);

        Assert.Equal(BuildingBlocks.Domain.Abstractions.Errors.ErrorType.NotFound, result.Error?.Type);
        Assert.Equal("customer_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task Quote_KeepsEachLineInItsPriceTypesCurrency_AndTotalsPerCurrency()
    {
        var quote = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(MixedCustomerId,
            [new WorkspaceInputLine("105", 2, -0.5m), new WorkspaceInputLine("101", 1, -10m)]),
            CancellationToken.None)).Value;

        Assert.Equal([("105", "USD", 24m), ("101", "UAH", 240m)],
            quote.Lines.Select(x => (x.ProductId, x.Currency, x.LineAmount)));
        Assert.Equal([new WorkspaceCurrencyTotal("UAH", 240m, -10m), new WorkspaceCurrencyTotal("USD", 24m, -1m)],
            quote.Totals);
        // The legacy total holds the hryvnia lines only, for the mobile app.
        Assert.Equal(240m, quote.TotalAmount);
    }

    [Fact]
    public async Task Quote_KeepsADollarDiscountAtOneDollar()
    {
        var result = await Pricing.QuoteAsync(
            new WorkspaceQuoteRequest(MixedCustomerId, [new WorkspaceInputLine("105", 1, -11.51m)]), CancellationToken.None);

        Assert.Equal("price_below_minimum", result.Error?.Code);
        Assert.Contains("$", result.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomerPrices_CarryTheCurrency_EvenWithoutAPrice()
    {
        var result = (await Pricing.GetCustomerPricesAsync(
            new WorkspaceCustomerPricesRequest(MixedCustomerId, ["105", "101", "104", "999"]), CancellationToken.None)).Value;

        Assert.Equal([("105", 12.5m, "USD"), ("101", 250m, "UAH"), ("104", (decimal?)null, "USD"), ("999", null, null)],
            result.Prices.Select(x => (x.ProductId, x.UnitPrice, x.Currency)));
    }

    [Fact]
    public async Task QuoteAndCustomerPrices_NameEachLinesPriceType_AndTheRuleCategoryThatChoseIt()
    {
        // Spec sales/010 R-13: 101 sits two levels under the rule's category 10; 105 takes the default type.
        var quote = (await Pricing.QuoteAsync(new WorkspaceQuoteRequest(MixedCustomerId,
            [new WorkspaceInputLine("101", 1), new WorkspaceInputLine("105", 1)]), CancellationToken.None)).Value;
        var prices = (await Pricing.GetCustomerPricesAsync(
            new WorkspaceCustomerPricesRequest(MixedCustomerId, ["104", "999"]), CancellationToken.None)).Value;

        Assert.Equal([("101", DefaultType, "Тип 2", (int?)10), ("105", DollarType, "*ОПТ $", null)],
            quote.Lines.Select(x => (x.ProductId, x.PriceTypeId, x.PriceTypeName, x.PriceTypeRuleCategoryId)));
        Assert.Equal([("104", (int?)DollarType, "*ОПТ $", (int?)null), ("999", null, null, null)],
            prices.Prices.Select(x => (x.ProductId, x.PriceTypeId, x.PriceTypeName, x.PriceTypeRuleCategoryId)));
    }

    private static void AddCategory(CatalogDbContext db, int id, int? parentId)
    {
        var path = parentId is null ? CategoryPath.Root(id.ToString()) : CategoryPath.Create($"n{parentId}.n{id}");
        db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(id), "000000001", $"Category {id}", $"category-{id}",
            path, parentId is null ? null : ProductCategoryId.Create(parentId.Value)).Value);
    }

    private static void AddProduct(CatalogDbContext db, int id, int categoryId, decimal stock,
        params (int Type, decimal Amount)[] prices)
    {
        db.Products.Add(Product.Create(ProductId.Create(id), "000000001", $"Товар {id}", $"product-{id}",
            ProductCategoryId.Create(categoryId), DateTimeOffset.UtcNow, stock, 1, false, false).Value);
        foreach (var (type, amount) in prices)
            db.ProductPrices.Add(ProductPrice.Create("000000001", ProductId.Create(id), PriceTypeId.Create(type),
                Money.Create(amount, type == DollarType ? CurrencyCode.Usd : CurrencyCode.Uah).Value).Value);
    }
}
