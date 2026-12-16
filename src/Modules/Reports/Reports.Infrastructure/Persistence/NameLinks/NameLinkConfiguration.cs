using Reports.Domain.Names;

namespace Reports.Infrastructure.Persistence.NameLinks;

internal sealed class NameLinkConfiguration : IEntityTypeConfiguration<NameLink>
{
    public void Configure(EntityTypeBuilder<NameLink> builder)
    {
        builder.ToTable("NameLinks");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Id)
            .HasConversion(id => id.Value, value => NameLinkId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(link => link.Kind).HasConversion<int>().IsRequired();
        builder.Property(link => link.NameKey).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(link => link.Name).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(link => link.TargetCode).HasMaxLength(LinkTarget.CodeMaxLength);
        builder.Property(link => link.TargetName).HasMaxLength(LinkTarget.NameMaxLength);
        builder.Property(link => link.IsManual).IsRequired();
        builder.Property(link => link.NotInAdmin).IsRequired().HasDefaultValue(false);
        // R-10: a link has a target unless it is a buyer marked «not in the Admin».
        builder.ToTable(table => table.HasCheckConstraint("CK_NameLinks_TargetOrMark",
            "\"NotInAdmin\" OR (\"TargetCode\" IS NOT NULL AND \"TargetName\" IS NOT NULL)"));
        builder.Ignore(link => link.Target);

        // R-8: one link per kind and name, kept for every month.
        builder.HasIndex(link => new { link.Kind, link.NameKey }).IsUnique();
    }
}
