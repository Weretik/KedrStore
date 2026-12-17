using Reports.Domain.StockMonths;
using Reports.Domain.StockMonths.Rows;

namespace Reports.Infrastructure.Persistence.StockMonths;

internal sealed class StockRowConfiguration : IEntityTypeConfiguration<StockRow>
{
    public void Configure(EntityTypeBuilder<StockRow> builder)
    {
        builder.ToTable("StockRows");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id)
            .HasConversion(id => id.Value, value => StockRowId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(row => row.Month).IsRequired();
        builder.Property(row => row.Code).HasMaxLength(StockCode.MaxLength).IsRequired();
        builder.Property(row => row.Name).HasMaxLength(StockRow.NameMaxLength).IsRequired();
        builder.Property(row => row.Group).HasMaxLength(StockRow.NameMaxLength);
        builder.Property(row => row.Start).HasPrecision(18, 3);
        builder.Property(row => row.In).HasPrecision(18, 3);
        builder.Property(row => row.Out).HasPrecision(18, 3);
        builder.Property(row => row.End).HasPrecision(18, 3);

        // S-21: one product's months; S-5: rows of a month.
        builder.HasIndex(row => new { row.Code, row.Month });
        builder.HasIndex(row => row.Month);
    }
}
