using Reports.Domain.CodeLinks;
using Reports.Domain.StockMonths;

namespace Reports.Infrastructure.Persistence.CodeLinks;

internal sealed class HiddenStockCodeConfiguration : IEntityTypeConfiguration<HiddenStockCode>
{
    public void Configure(EntityTypeBuilder<HiddenStockCode> builder)
    {
        builder.ToTable("HiddenStockCodes");
        builder.HasKey(hidden => hidden.Id);
        builder.Property(hidden => hidden.Id)
            .HasConversion(id => id.Value, value => HiddenStockCodeId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(hidden => hidden.Code).HasMaxLength(StockCode.MaxLength).IsRequired();

        // S-10: one mark per code.
        builder.HasIndex(hidden => hidden.Code).IsUnique();
    }
}
