using Identity.Domain.Roles;

namespace Identity.Infrastructure.Persistence.Roles;

/// <summary>
/// Staff roles (spec identity/003): one row per <c>AspNetRoles</c> row of a staff role, with the same id. The
/// repository adds and removes both in one save. Permissions are a text array in catalog order.
/// </summary>
internal sealed class StaffRoleConfiguration : IEntityTypeConfiguration<StaffRole>
{
    public void Configure(EntityTypeBuilder<StaffRole> builder)
    {
        builder.ToTable("StaffRoles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id)
            .HasConversion(id => id.Value, value => StaffRoleId.FromStorage(value))
            .ValueGeneratedNever();
        builder.Property(role => role.Key).HasMaxLength(StaffRole.KeyMaxLength).IsRequired();
        builder.Property(role => role.Title)
            .HasConversion(title => title.Text, value => RoleTitle.FromStorage(value))
            .HasMaxLength(RoleTitle.MaxLength).IsRequired();
        builder.Property<string>(StaffRoleColumns.TitleKey).HasMaxLength(RoleTitle.MaxLength).IsRequired();
        builder.Property(role => role.Description).HasMaxLength(StaffRole.DescriptionMaxLength).IsRequired();
        builder.Property(role => role.IsLocked).IsRequired();
        builder.PrimitiveCollection<List<string>>(StaffRoleColumns.PermissionsField)
            .HasColumnName("Permissions")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();
        builder.Ignore(role => role.Permissions);
        builder.Ignore(role => role.EffectiveCodes);

        // Database rules 4: a form that read an older version answers 409 instead of overwriting.
        builder.Property<uint>(StaffRoleColumns.Version).IsRowVersion();

        // R-3: one role per title, whatever the case; the key is the sign-in role name.
        builder.HasIndex(StaffRoleColumns.TitleKey).IsUnique();
        builder.HasIndex(role => role.Key).IsUnique();
    }
}
