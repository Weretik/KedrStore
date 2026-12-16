namespace Reports.Infrastructure.Persistence.UploadKeys;

internal sealed class UploadKeyConfiguration : IEntityTypeConfiguration<UploadKey>
{
    public void Configure(EntityTypeBuilder<UploadKey> builder)
    {
        builder.ToTable("UploadKeys");
        builder.HasKey(key => key.Id);
        builder.Property(key => key.Id)
            .HasConversion(id => id.Value, value => UploadKeyId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(key => key.Prefix).HasMaxLength(UploadKeySecret.PrefixLength).IsRequired();
        builder.Property(key => key.Hash).HasMaxLength(UploadKeySecret.HashLength).IsFixedLength().IsRequired();
        builder.Ignore(key => key.IsActive);

        // R-12: every upload looks the key up by its hash.
        builder.HasIndex(key => key.Hash).IsUnique();
    }
}
