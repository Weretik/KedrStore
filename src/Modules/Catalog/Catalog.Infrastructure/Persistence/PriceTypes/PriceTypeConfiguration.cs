using BuildingBlocks.Domain.Monetary;
using Catalog.Domain.PriceTypes;

namespace Catalog.Infrastructure.Persistence.PriceTypes;

public class PriceTypeConfiguration : IEntityTypeConfiguration<PriceType>
{
    public void Configure(EntityTypeBuilder<PriceType> builder)
    {
        builder.ToTable("PriceType");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.PriceTypeName)
            .HasMaxLength(100)
            .IsRequired();

        // Spec sales/010 R-01: the currency is ours, never sent by 1C; the migration fills the old rows.
        builder.Property(c => c.Currency)
            .HasConversion(currency => currency.Value, value => CurrencyCode.FromStorage(value))
            .HasMaxLength(3)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();
    }
}
