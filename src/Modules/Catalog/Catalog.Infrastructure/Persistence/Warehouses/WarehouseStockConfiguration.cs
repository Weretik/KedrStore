using Catalog.Domain.Products;
using Catalog.Domain.Warehouses;

namespace Catalog.Infrastructure.Persistence.Warehouses;

public sealed class WarehouseStockConfiguration : IEntityTypeConfiguration<WarehouseStock>
{
    public void Configure(EntityTypeBuilder<WarehouseStock> builder)
    {
        builder.ToTable("WarehouseStocks");
        // The key serves «stock of these products»; the foreign key index on the warehouse serves «products of a warehouse».
        builder.HasKey(stock => new { stock.ProductId, stock.WarehouseId });
        builder.Property(stock => stock.Quantity).HasPrecision(18, 2);

        builder.HasOne<Product>().WithMany().HasForeignKey(stock => stock.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(stock => stock.WarehouseId).OnDelete(DeleteBehavior.Cascade);
    }
}
