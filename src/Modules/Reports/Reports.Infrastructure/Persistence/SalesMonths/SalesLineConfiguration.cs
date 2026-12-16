using Reports.Domain.Names;

namespace Reports.Infrastructure.Persistence.SalesMonths;

internal sealed class SalesLineConfiguration : IEntityTypeConfiguration<SalesLine>
{
    public void Configure(EntityTypeBuilder<SalesLine> builder)
    {
        builder.ToTable("SalesLines");
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id)
            .HasConversion(id => id.Value, value => SalesLineId.FromStorage(value))
            .HasColumnType("bigint").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
        builder.Property(line => line.Month).IsRequired();
        builder.Property(line => line.BuyerName).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(line => line.BuyerKey).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(line => line.ProductName).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(line => line.ProductKey).HasMaxLength(ReportName.MaxLength).IsRequired();
        builder.Property(line => line.Quantity).HasPrecision(18, 3);
        builder.Property(line => line.Turnover).HasPrecision(18, 2);
        builder.Property(line => line.Currency)
            .HasConversion(currency => currency.Value, value => CurrencyCode.FromStorage(value))
            .HasMaxLength(SalesLine.CurrencyMaxLength).IsRequired();
        builder.Ignore(line => line.Buyer);
        builder.Ignore(line => line.Product);

        // R-5, R-6: sums by month and product; R-8: names by key.
        builder.HasIndex(line => new { line.Month, line.ProductKey });
        builder.HasIndex(line => new { line.BuyerKey, line.Month });
        // Database rules 2.1: the search words are LIKE patterns on the lower-case keys.
        builder.HasIndex(line => line.ProductKey)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("IX_SalesLines_ProductKey_trgm");
        builder.HasIndex(line => line.BuyerKey)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("IX_SalesLines_BuyerKey_trgm");
    }
}
