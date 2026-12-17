using Reports.Domain.CodeLinks;
using Reports.Domain.Names;
using Reports.Domain.StockMonths;

namespace Reports.Infrastructure.Persistence.CodeLinks;

internal sealed class CodeLinkConfiguration : IEntityTypeConfiguration<CodeLink>
{
    public void Configure(EntityTypeBuilder<CodeLink> builder)
    {
        builder.ToTable("CodeLinks");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Id)
            .HasConversion(id => id.Value, value => CodeLinkId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(link => link.NameKey).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(link => link.Name).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(link => link.Code).HasMaxLength(StockCode.MaxLength);
        builder.Property(link => link.NotProduct).IsRequired();
        // S-9: a link has a code or is «Не товар».
        builder.ToTable(table => table.HasCheckConstraint("CK_CodeLinks_CodeOrNotProduct",
            "\"NotProduct\" OR \"Code\" IS NOT NULL"));

        // S-9: one decision per sales name; a racing first link stops here (409).
        builder.HasIndex(link => link.NameKey).IsUnique();
    }
}
