using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Texts;

namespace Catalog.Infrastructure.Persistence.Groups;

public sealed class ProductGroupTextConfiguration : IEntityTypeConfiguration<ProductGroupText>
{
    public void Configure(EntityTypeBuilder<ProductGroupText> builder)
    {
        builder.ToTable("CatalogProductGroupTexts");
        builder.HasKey(x => new { x.GroupId, x.Language });
        // PostgreSQL xmin: a stale admin save answers 409 (database rules 4).
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.GroupId).HasConversion(ProductGroupConfiguration.GroupIdConvert);
        builder.Property(x => x.Language).HasMaxLength(2);
        builder.Property(x => x.ShortDescription).HasMaxLength(ProductGroupText.ShortDescriptionMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(ProductGroupDescription.MaxLength).IsRequired();
        builder.Property(x => x.DescriptionHtml).HasMaxLength(ProductGroupDescription.MaxLength).IsRequired();
        builder.Property(x => x.SeoTitle).HasMaxLength(ProductGroupText.SeoTitleMaxLength).IsRequired();
        builder.Property(x => x.SeoDescription).HasMaxLength(ProductGroupText.SeoDescriptionMaxLength).IsRequired();

        builder.HasOne<ProductGroup>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
    }
}
