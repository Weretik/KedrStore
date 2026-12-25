using Catalog.Domain.Groups.Documents;

namespace Catalog.Infrastructure.Persistence.Groups.Documents;

public sealed class ProductGroupDocumentConfiguration : IEntityTypeConfiguration<ProductGroupDocument>
{
    private static readonly ValueConverter<ProductGroupDocumentId, int> DocumentIdConvert =
        new(id => id.Value, value => ProductGroupDocumentId.FromStorage(value));

    public void Configure(EntityTypeBuilder<ProductGroupDocument> builder)
    {
        builder.ToTable("CatalogProductGroupDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(DocumentIdConvert).ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(x => x.GroupId).HasConversion(ProductGroupConfiguration.GroupIdConvert);
        builder.Property(x => x.TitleUk).HasMaxLength(ProductGroupDocumentTitle.MaxLength).IsRequired();
        builder.Property(x => x.TitleRu).HasMaxLength(ProductGroupDocumentTitle.MaxLength).IsRequired();

        builder.HasIndex(x => x.GroupId).HasDatabaseName("IX_CatalogProductGroupDocuments_GroupId");
        // A file belongs to one document, so removing the document may delete the file.
        builder.HasIndex(x => x.FileId).IsUnique().HasDatabaseName("UX_CatalogProductGroupDocuments_FileId");
    }
}
