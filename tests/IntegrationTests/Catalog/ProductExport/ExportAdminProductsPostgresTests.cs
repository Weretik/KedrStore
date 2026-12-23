using BuildingBlocks.Domain.Identifiers;
using Catalog.Application.Abstractions.Files;
using Catalog.Application.Features.Products.Queries.ExportAdminProducts;
using Catalog.Application.Features.Products.Shared;
using Catalog.Domain.Categories;
using Catalog.Domain.Products;
using Catalog.Infrastructure.Persistence;
using IntegrationTests.TestSupport.Database;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Catalog.ProductExport;

/// <summary>Spec catalog/015 PE-02, PE-03, PE-05: the export query runs as SQL on real PostgreSQL.</summary>
[Collection(CatalogPostgresCollection.Name)]
public sealed class ExportAdminProductsPostgresTests(CatalogPostgresFixture postgres)
{
    private static readonly DateTimeOffset Created = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Handler_ReadsTheBranchById_WithTheResultOfTheSiteMark()
    {
        postgres.SkipIfUnavailable();
        await using (var db = postgres.CreateContext())
        {
            await db.Database.ExecuteSqlRawAsync(
                """TRUNCATE catalog."ProductListProjections", catalog."Products", catalog."ProductCategories" CASCADE;""");
            AddCategory(db, 10, "n10", null);
            AddCategory(db, 11, "n10.n11", 10);
            AddCategory(db, 20, "n20", null);
            await db.SaveChangesAsync();
            AddProduct(db, 903, 11, onSite: true);
            AddProduct(db, 901, 10, onSite: false);
            AddProduct(db, 902, 20, onSite: true);
            await db.SaveChangesAsync();
        }

        await using var context = postgres.CreateContext();
        var writer = new RecordingWriter();

        await new ExportAdminProductsHandler(context, writer)
            .Handle(new ExportAdminProductsQuery([10]), CancellationToken.None);

        Assert.Equal(
            [new ProductExportRow(901, "Замок 901", false, true, false), new ProductExportRow(903, "Замок 903", true, true, false)],
            writer.Rows);
    }

    private static void AddCategory(CatalogDbContext db, int id, string path, int? parentId)
        => db.Categories.Add(ProductCategory.Create(ProductCategoryId.Create(id), "000005513", $"Категорія {id}",
            $"category-{id}", CategoryPath.Create(path),
            parentId is { } parent ? ProductCategoryId.Create(parent) : null).Value);

    private static void AddProduct(CatalogDbContext db, int id, int categoryId, bool onSite)
    {
        var product = Product.Create(ProductId.Create(id), "000005513", $"Замок {id}", $"zamok-{id}",
            ProductCategoryId.Create(categoryId), Created, 5, 1, isSale: false, isNew: true, exportToSite: onSite).Value;
        db.Products.Add(product);
        db.ProductListProjections.Add(ProductListProjection.Create(product.Id, product.Name, product.Name,
            product.ProductSlug, string.Empty, product.CategoryId, $"category-{categoryId}", inStock: true,
            isSale: product.IsSale, isNew: product.IsNew, exportToSite: product.ExportToSite, retailPrice: 100));
    }

    private sealed class RecordingWriter : IProductExportWriter
    {
        public IReadOnlyList<ProductExportRow> Rows { get; private set; } = [];

        public byte[] Write(IReadOnlyList<ProductExportRow> products)
        {
            Rows = products;
            return [];
        }
    }
}
