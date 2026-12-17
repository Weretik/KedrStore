using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Reports.Domain.StockUploads;
using Reports.Domain.Uploads;

namespace Reports.Infrastructure.Persistence.StockUploads;

internal sealed class StockUploadConfiguration : IEntityTypeConfiguration<StockUpload>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<StockUpload> builder)
    {
        builder.ToTable("StockUploads");
        builder.HasKey(upload => upload.Id);
        builder.Property(upload => upload.Id)
            .HasConversion(id => id.Value, value => StockUploadId.FromStorage(value))
            .ValueGeneratedNever();
        builder.Property(upload => upload.FileName).HasMaxLength(UploadErrors.FileNameMaxLength).IsRequired();
        builder.Property(upload => upload.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(upload => upload.Error).HasMaxLength(UploadErrors.ErrorMaxLength);
        // The file until the upload finishes (S-2); PostgreSQL keeps a large value out of the row.
        builder.Property(upload => upload.Content).HasColumnType("bytea");
        builder.Property(upload => upload.Result)
            .HasColumnType("jsonb")
            .HasConversion(
                result => result == null ? null : JsonSerializer.Serialize(result.Value, Json),
                json => json == null ? null : JsonSerializer.Deserialize<StockUploadResult>(json, Json),
                new ValueComparer<StockUploadResult?>(
                    (left, right) => JsonSerializer.Serialize(left, Json) == JsonSerializer.Serialize(right, Json),
                    result => JsonSerializer.Serialize(result, Json).GetHashCode(StringComparison.Ordinal),
                    result => result));

        // The queue is read by status, oldest first; the admin list newest first.
        builder.HasIndex(upload => new { upload.Status, upload.CreatedAt });
        builder.HasIndex(upload => upload.CreatedAt);
    }
}
