namespace Reports.Infrastructure.Persistence.SalesMonths;

internal sealed class SalesMonthConfiguration : IEntityTypeConfiguration<SalesMonth>
{
    public void Configure(EntityTypeBuilder<SalesMonth> builder)
    {
        builder.ToTable("SalesMonths");
        builder.HasKey(month => month.Id);
        builder.Property(month => month.Id)
            .HasConversion(id => id.Value, value => SalesMonthId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(month => month.Month).IsRequired();
        builder.Property(month => month.PeriodFrom).IsRequired();
        builder.Property(month => month.PeriodTo).IsRequired();
        builder.Property(month => month.SourceName).HasMaxLength(SalesMonth.SourceNameMaxLength).IsRequired();
        builder.Ignore(month => month.Period);

        // R-4: one stored report per month; a new upload replaces its lines.
        builder.HasIndex(month => month.Month).IsUnique();

        builder.HasMany(month => month.Lines)
            .WithOne()
            .HasForeignKey("SalesMonthId")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.Navigation(month => month.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
