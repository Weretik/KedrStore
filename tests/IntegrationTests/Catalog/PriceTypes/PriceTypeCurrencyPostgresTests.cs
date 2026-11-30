using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Domain.Monetary;
using Catalog.Application.Features.PriceTypes.Commands.SetPriceTypeCurrency;
using Catalog.Contracts.Pricing;
using Catalog.Domain.Categories;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Prices;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IntegrationTests.Catalog.PriceTypes;

/// <summary>
/// Spec sales/010 SC-02 on PostgreSQL: a currency change re-stamps every price of the type in the same transaction,
/// and the 1C sync keeps the currency staff set.
/// </summary>
[Collection(CatalogPostgresCollection.Name)]
public sealed class PriceTypeCurrencyPostgresTests(CatalogPostgresFixture postgres)
{
    private const int Wholesale = 7;
    private const int Other = 2;

    [SkippableFact]
    public async Task ChangingTheCurrency_ReStampsEveryPriceOfTheType_AndNoOther()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();

        await using (var db = postgres.CreateContext())
        {
            var result = await Handler(db).Handle(new SetPriceTypeCurrencyCommand(Wholesale, "USD"), CancellationToken.None);
            Assert.Equal(new AdminPriceTypeDto(Wholesale, "****5 ЗАКУП", "USD"), result.Value);
        }

        await using var check = postgres.CreateContext();
        Assert.Equal(CurrencyCode.Usd, (await check.PriceTypes.SingleAsync(type => type.Id == PriceTypeId.Create(Wholesale))).Currency);
        Assert.Equal([(Other, "UAH"), (Wholesale, "USD")], await check.ProductPrices.AsNoTracking()
            .OrderBy(price => price.PriceTypeId)
            .Select(price => new { Type = price.PriceTypeId.Value, price.CurrencyIso })
            .Select(price => ValueTuple.Create(price.Type, price.CurrencyIso))
            .ToListAsync());
    }

    [SkippableFact]
    public async Task TheOneCSync_RenamesButKeepsTheCurrency()
    {
        postgres.SkipIfUnavailable();
        await SeedAsync();
        await using (var db = postgres.CreateContext())
            Assert.True((await Handler(db).Handle(new SetPriceTypeCurrencyCommand(Wholesale, "USD"), CancellationToken.None)).IsSuccess);

        await using (var db = postgres.CreateContext())
        {
            var type = await db.PriceTypes.SingleAsync(item => item.Id == PriceTypeId.Create(Wholesale));
            type.UpdateName("****5 ЗАКУП НОВИЙ");
            await db.SaveChangesAsync();
        }

        await using var check = postgres.CreateContext();
        var stored = await check.PriceTypes.AsNoTracking().SingleAsync(item => item.Id == PriceTypeId.Create(Wholesale));
        Assert.Equal(("****5 ЗАКУП НОВИЙ", CurrencyCode.Usd), (stored.PriceTypeName, stored.Currency));
    }

    private static SetPriceTypeCurrencyHandler Handler(CatalogDbContext db) => new(
        new CatalogEfRepository<PriceType>(db), db, new CatalogTransaction(db),
        Options.Create(new CatalogPricingOptions()), NullLogger<SetPriceTypeCurrencyHandler>.Instance);

    private async Task SeedAsync()
    {
        await using var db = postgres.CreateContext();
        await db.ProductPrices.ExecuteDeleteAsync();
        await db.PriceTypes.Where(type => type.Id == PriceTypeId.Create(Wholesale) || type.Id == PriceTypeId.Create(Other))
            .ExecuteDeleteAsync();
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(Wholesale), "****5 ЗАКУП"));
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(Other), "*ОПТ ГРН"));
        if (!await db.Categories.AnyAsync(category => category.Id == ProductCategoryId.Create(9010)))
            db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(9010), "000009010", "Ручки",
                "ruchky-9010", CategoryPath.Create("n9010")).Value);
        if (!await db.Products.AnyAsync(product => product.Id == ProductId.Create(9011)))
            db.Products.Add(Product.Create(ProductId.Create(9011), "000009010", "Ручка 9011", "ruchka-9011",
                ProductCategoryId.Create(9010), DateTimeOffset.UtcNow, 5, 1, false, false, true).Value);
        await db.SaveChangesAsync();
        db.ProductPrices.Add(ProductPrice.Create("000009010", ProductId.Create(9011), PriceTypeId.Create(Wholesale),
            Money.Create(10m, CurrencyCode.Uah).Value).Value);
        db.ProductPrices.Add(ProductPrice.Create("000009010", ProductId.Create(9011), PriceTypeId.Create(Other),
            Money.Create(400m, CurrencyCode.Uah).Value).Value);
        await db.SaveChangesAsync();
    }
}
