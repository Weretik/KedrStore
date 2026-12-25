using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Documents;

namespace Catalog.Infrastructure.Persistence.Groups.Documents;

public sealed class ProductGroupDocumentListConfiguration : IEntityTypeConfiguration<ProductGroupDocumentList>
{
    public void Configure(EntityTypeBuilder<ProductGroupDocumentList> builder)
    {
        builder.ToTable("CatalogProductGroupDocumentLists");
        builder.HasKey(x => x.GroupId);
        builder.Property(x => x.GroupId).HasConversion(ProductGroupConfiguration.GroupIdConvert).ValueGeneratedNever();
        // PostgreSQL xmin: a stale admin save answers 409 (database rules 4).
        builder.Property(x => x.Version).IsRowVersion();

        builder.HasOne<ProductGroup>().WithOne().HasForeignKey<ProductGroupDocumentList>(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Documents).WithOne().HasForeignKey(document => document.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Documents).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
