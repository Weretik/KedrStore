using Reports.Domain.StockMonths;

namespace Reports.Infrastructure.Persistence.StockMonths;

internal sealed class StockMonthConfiguration : IEntityTypeConfiguration<StockMonth>
{
    public void Configure(EntityTypeBuilder<StockMonth> builder)
    {
        builder.ToTable("StockMonths");
        builder.HasKey(month => month.Id);
        builder.Property(month => month.Id)
            .HasConversion(id => id.Value, value => StockMonthId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(month => month.Month).IsRequired();
        builder.Property(month => month.PeriodFrom).IsRequired();
        builder.Property(month => month.PeriodTo).IsRequired();
        builder.Property(month => month.IsPartial).IsRequired();
        builder.Property(month => month.SourceName).HasMaxLength(StockMonth.SourceNameMaxLength).IsRequired();
        builder.Property(month => month.SkippedRows).IsRequired();

        // S-4: one stored movement report per month; a new upload replaces its rows.
        builder.HasIndex(month => month.Month).IsUnique();

        builder.HasMany(month => month.Rows)
            .WithOne()
            .HasForeignKey("StockMonthId")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.Navigation(month => month.Rows).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
