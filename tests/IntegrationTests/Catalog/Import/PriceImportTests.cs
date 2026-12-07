using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Features.OneCSync.Source.Prices;
using Catalog.Domain.Categories;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Prices;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using BuildingBlocks.Domain.Monetary;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.Import;

/// <summary>
/// The 1C price import reads what it needs in a few queries and saves once (database rules 1.2 and 3.1; audit
/// 2026-11-15 finding C): prices are added, changed and removed together, and a price of an unknown product or price
/// type is skipped; each price takes its price type's currency (spec sales/010).
/// </summary>
public sealed class PriceImportTests
{
    private const int Retail = 12;
    private const int Wholesale = 14;
    private const int UnknownType = 99;

    [Fact]
    public async Task Import_AddsChangesAndRemovesPrices_InOneSave_AndSkipsUnknownProducts()
    {
        var saves = new SaveCounter();
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(saves).Options);
        Seed(db);
        saves.Count = 0;
        var oneC = new FakeOneC
        {
            Prices =
            [
                new OneCPriceDto(1, Retail, 150),
                new OneCPriceDto(2, Retail, 200),
                new OneCPriceDto(2, Wholesale, 180),
                new OneCPriceDto(2, Wholesale, 170),
                new OneCPriceDto(999, Retail, 10),
                new OneCPriceDto(1, UnknownType, 10)
            ]
        };

        await PricesJob(db, oneC).RunAsync(Root, CancellationToken.None, rebuildProjection: false);

        var prices = await db.ProductPrices.AsNoTracking()
            .Select(price => new { Product = price.ProductId.Value, Type = price.PriceTypeId.Value, price.Amount })
            .OrderBy(price => price.Product).ThenBy(price => price.Type)
            .ToListAsync();
        Assert.Equal(
            [new { Product = 1, Type = Retail, Amount = 150m }, new { Product = 2, Type = Retail, Amount = 200m },
                new { Product = 2, Type = Wholesale, Amount = 170m }],
            prices);
        Assert.Equal(1, saves.Count);
    }

    [Fact]
    public async Task Import_StampsEachPriceWithItsPriceTypeCurrency()
    {
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        Seed(db);
        // Spec sales/010 R-02: 1C sends no currency; type 12 is in dollars, type 14 in hryvnias.
        var oneC = new FakeOneC
        {
            Prices = [new OneCPriceDto(1, Retail, 5), new OneCPriceDto(1, Wholesale, 90), new OneCPriceDto(2, Retail, 7)]
        };

        await PricesJob(db, oneC).RunAsync(Root, CancellationToken.None, rebuildProjection: false);

        var currencies = await db.ProductPrices.AsNoTracking()
            .Select(price => new { Product = price.ProductId.Value, Type = price.PriceTypeId.Value, price.CurrencyIso })
            .OrderBy(price => price.Product).ThenBy(price => price.Type)
            .ToListAsync();
        Assert.Equal(["USD", "UAH", "USD"], currencies.Select(price => price.CurrencyIso));
    }

    [Fact]
    public async Task Import_KeepsPricesLockedByTheOwnersFile_AndSyncsTheRest()
    {
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        Seed(db);
        var locked = Price(2, Retail, 341);
        locked.SetFromFile(341m, lockFromOneC: true, DateTimeOffset.UtcNow);
        db.ProductPrices.Add(locked);
        db.ProductPrices.Add(Price(2, Wholesale, 300));
        await db.SaveChangesAsync();
        // Spec catalog/010 SC-RP04: 1C sends a new retail price for product 2 and stops sending product 1's retail.
        var oneC = new FakeOneC
        {
            Prices = [new OneCPriceDto(1, Wholesale, 95), new OneCPriceDto(2, Retail, 250), new OneCPriceDto(2, Wholesale, 310)]
        };

        await PricesJob(db, oneC).RunAsync(Root, CancellationToken.None, rebuildProjection: false);

        Assert.Equal(
            [new PriceRow(1, Wholesale, 95m), new PriceRow(2, Retail, 341m),
                new PriceRow(2, Wholesale, 310m)],
            await Snapshot(db));

        (await db.ProductPrices.SingleAsync(price => price.Id == locked.Id)).UnlockFromOneC();
        await db.SaveChangesAsync();
        await PricesJob(db, oneC).RunAsync(Root, CancellationToken.None, rebuildProjection: false);

        Assert.Contains(new PriceRow(2, Retail, 250m), await Snapshot(db));
    }

    private static Task<List<PriceRow>> Snapshot(CatalogDbContext db)
        => db.ProductPrices.AsNoTracking()
            .Select(price => new PriceRow(price.ProductId.Value, price.PriceTypeId.Value, price.Amount))
            .OrderBy(price => price.Product).ThenBy(price => price.Type)
            .ToListAsync();

    private static void Seed(CatalogDbContext db)
    {
        db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(10), Root, "Замки", "zamky",
            CategoryPath.Create("n10")).Value);
        foreach (var id in new[] { 1, 2 })
        {
            db.Products.Add(Product.Create(ProductId.Create(id), Root, $"Product {id}", $"product-{id}",
                ProductCategoryId.Create(10), DateTimeOffset.UtcNow, 0, 1, false, false, true).Value);
        }

        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(Retail), "РОЗНИЦА $"));
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(Wholesale), "Опт"));
        db.ProductPrices.Add(Price(1, Retail, 100));
        db.ProductPrices.Add(Price(1, Wholesale, 90));
        db.SaveChanges();
    }

    private static ProductPrice Price(int productId, int priceTypeId, decimal amount)
        => ProductPrice.Create(Root, ProductId.Create(productId), PriceTypeId.Create(priceTypeId),
            Money.Create(amount, CurrencyCode.Uah).Value).Value;

    private sealed class SaveCounter : SaveChangesInterceptor
    {
        public int Count { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Count++;
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed record PriceRow(int Product, int Type, decimal Amount);
}
