using Catalog.Domain.Warehouses;

namespace Catalog.Infrastructure.Persistence.Warehouses;

public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses");
        builder.HasKey(warehouse => warehouse.Id);
        builder.Property(warehouse => warehouse.Id).ValueGeneratedNever();
        builder.Property(warehouse => warehouse.Name).HasMaxLength(Warehouse.MaxNameLength).IsRequired();
        // Spec catalog/017 WS-02: written by staff, never by the 1C sync.
        builder.Property(warehouse => warehouse.Description).HasMaxLength(Warehouse.MaxDescriptionLength);
    }
}
