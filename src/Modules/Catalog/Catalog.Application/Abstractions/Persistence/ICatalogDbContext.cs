using Catalog.Domain.Attributes;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Texts;
using Catalog.Domain.Groups.Documents;
using Catalog.Domain.Attributes.Aliases;
using Catalog.Domain.Groups.Members;
using Catalog.Domain.Attributes.ProductValues;
using Catalog.Domain.Warehouses;

namespace Catalog.Application.Abstractions.Persistence;

public interface IReadCatalogDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductPrice> ProductPrices { get; }
    DbSet<ProductTranslation> ProductTranslations { get; }
    DbSet<ProductListProjection> ProductListProjections { get; }
    DbSet<ProductCategory> Categories { get; }
    DbSet<PriceType> PriceTypes { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<WarehouseStock> WarehouseStocks { get; }
    DbSet<SlugHistoryEntry> SlugHistory { get; }
    DbSet<CategoryContent> CategoryContents { get; }
    DbSet<CatalogAttribute> Attributes { get; }
    DbSet<AttributeValue> AttributeValues { get; }
    DbSet<AttributeAlias> AttributeAliases { get; }
    DbSet<AttributeAliasCategoryValue> AttributeAliasCategoryValues { get; }
    DbSet<AttributeAliasMeaning> AttributeAliasMeanings { get; }
    DbSet<CategoryAttribute> CategoryAttributes { get; }
    DbSet<ProductAttributeValue> ProductAttributeValues { get; }
    DbSet<ProductAttributeReview> ProductAttributeReviews { get; }
    DbSet<ProductGroup> ProductGroups { get; }
    DbSet<ProductGroupMember> ProductGroupMembers { get; }
    DbSet<ProductGroupAxis> ProductGroupAxes { get; }
    DbSet<ProductGroupText> ProductGroupTexts { get; }
    DbSet<ProductGroupDocumentList> ProductGroupDocumentLists { get; }
    DbSet<ProductGroupDocument> ProductGroupDocuments { get; }
}
