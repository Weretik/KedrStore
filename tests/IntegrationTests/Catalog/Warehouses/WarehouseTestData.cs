using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Domain.Monetary;
using Catalog.Domain.Categories;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Warehouses;
using Catalog.Infrastructure.Persistence;
using static IntegrationTests.Catalog.Import.CatalogImportTestSupport;

namespace IntegrationTests.Catalog.Warehouses;

/// <summary>Three products (the third of another 1C root) and warehouses for the tests of spec catalog/017.</summary>
internal static class WarehouseTestData
{
    public const string OtherRoot = "000007226";
    public static readonly DateTimeOffset Yesterday = new(2026, 12, 27, 5, 0, 0, TimeSpan.Zero);

    public static CatalogDbContext CreateWithProducts()
    {
        var db = CreateContext();
        db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(10), Root, "Замки", "zamky",
            CategoryPath.Create("n10")).Value);
        foreach (var (id, root) in new[] { (1, Root), (2, Root), (3, OtherRoot) })
            db.Products.Add(Product.Create(ProductId.Create(id), root, $"Product {id}", $"product-{id}",
                ProductCategoryId.Create(10), Yesterday, 0, 1, false, false, true).Value);
        db.SaveChanges();
        return db;
    }

    public static Warehouse AddWarehouse(this CatalogDbContext db, string id, string name)
    {
        var warehouse = Warehouse.Create(WarehouseId.Create(id).Value, name, Yesterday).Value;
        db.Warehouses.Add(warehouse);
        db.SaveChanges();
        return warehouse;
    }

    public static void AddStock(this CatalogDbContext db, int productId, string warehouseId, decimal quantity)
    {
        db.WarehouseStocks.Add(WarehouseStock.Create(ProductId.Create(productId), WarehouseId.Create(warehouseId).Value,
            quantity).Value);
        db.SaveChanges();
    }

    public static void AddPrice(this CatalogDbContext db, int priceTypeId, string name, decimal amount, CurrencyCode currency)
    {
        db.PriceTypes.Add(PriceType.Create(PriceTypeId.Create(priceTypeId), name));
        db.ProductPrices.Add(ProductPrice.Create(Root, ProductId.Create(1), PriceTypeId.Create(priceTypeId),
            Money.Create(amount, currency).Value).Value);
        db.SaveChanges();
    }

    public static (int Product, string Warehouse, decimal Quantity)[] Stocks(this CatalogDbContext db) =>
        db.WarehouseStocks.AsEnumerable()
            .Select(stock => (stock.ProductId.Value, stock.WarehouseId.Value, stock.Quantity))
            .Order().ToArray();
}
