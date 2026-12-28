using BuildingBlocks.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Categories;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Categories;
using Catalog.Domain.Categories.Content;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Slugs;
using Catalog.Domain.Attributes;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Texts;
using Catalog.Domain.Groups.Documents;
using Catalog.Domain.Attributes.ProductValues;
using Catalog.Domain.Groups.Members;
using Catalog.Domain.Attributes.Aliases;
using Catalog.Domain.Warehouses;
using Catalog.Infrastructure.Persistence.Warehouses;

namespace Catalog.Infrastructure.Persistence;

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options), IReadCatalogDbContext
{
    /// <summary>The module's own schema: its tables and its migration history.</summary>
    public const string Schema = "catalog";

    public DbSet<ProductCategory> Categories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<ProductTranslation> ProductTranslations => Set<ProductTranslation>();
    public DbSet<ProductListProjection> ProductListProjections => Set<ProductListProjection>();
    public DbSet<PriceType> PriceTypes => Set<PriceType>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<SlugHistoryEntry> SlugHistory => Set<SlugHistoryEntry>();
    public DbSet<CategoryContent> CategoryContents => Set<CategoryContent>();
    public DbSet<CatalogAttribute> Attributes => Set<CatalogAttribute>();
    public DbSet<AttributeValue> AttributeValues => Set<AttributeValue>();
    public DbSet<AttributeAlias> AttributeAliases => Set<AttributeAlias>();
    public DbSet<AttributeAliasCategoryValue> AttributeAliasCategoryValues => Set<AttributeAliasCategoryValue>();
    public DbSet<AttributeAliasMeaning> AttributeAliasMeanings => Set<AttributeAliasMeaning>();
    public DbSet<CategoryAttribute> CategoryAttributes => Set<CategoryAttribute>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();
    public DbSet<ProductAttributeReview> ProductAttributeReviews => Set<ProductAttributeReview>();
    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();
    public DbSet<ProductGroupMember> ProductGroupMembers => Set<ProductGroupMember>();
    public DbSet<ProductGroupAxis> ProductGroupAxes => Set<ProductGroupAxis>();
    public DbSet<ProductGroupText> ProductGroupTexts => Set<ProductGroupText>();
    public DbSet<ProductGroupDocumentList> ProductGroupDocumentLists => Set<ProductGroupDocumentList>();
    public DbSet<ProductGroupDocument> ProductGroupDocuments => Set<ProductGroupDocument>();
    public void DiscardChanges() => ChangeTracker.Clear();
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddKernelIds();
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(255);
        configurationBuilder.Properties<WarehouseId>().HaveConversion<WarehouseIdConverter>().HaveMaxLength(WarehouseId.MaxLength);
        configurationBuilder.Properties<Uri>().HaveConversion<UriToStringConverter>().HaveMaxLength(2048);
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.HasPostgresExtension("ltree");
        modelBuilder.HasPostgresExtension("pg_trgm");
        // Ids of categories made by hand, outside 1C codes and the configured groups (spec catalog/012 MC-01).
        modelBuilder.HasSequence<int>(ManualCategoryIds.SequenceName).StartsAt(ManualCategoryIds.FirstId);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CatalogDbContext).Assembly,
            type => type.Namespace?.StartsWith("Catalog.Infrastructure") ?? false);

    }
}
