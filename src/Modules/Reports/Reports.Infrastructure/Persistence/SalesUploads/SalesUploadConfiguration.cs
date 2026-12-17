using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Reports.Domain.SalesUploads;
using Reports.Domain.Uploads;

namespace Reports.Infrastructure.Persistence.SalesUploads;

internal sealed class SalesUploadConfiguration : IEntityTypeConfiguration<SalesUpload>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<SalesUpload> builder)
    {
        builder.ToTable("SalesUploads");
        builder.HasKey(upload => upload.Id);
        builder.Property(upload => upload.Id)
            .HasConversion(id => id.Value, value => SalesUploadId.FromStorage(value))
            .ValueGeneratedNever();
        builder.Property(upload => upload.FileName).HasMaxLength(UploadErrors.FileNameMaxLength).IsRequired();
        // The column «Source» (admin or the removed upload key) stays one release so the previous release can still
        // write it (database rules 5.2, expand then contract); the next change drops it with reports.UploadKeys.
        builder.Property<string>("Source").HasMaxLength(16).HasDefaultValue("Admin");
        builder.Property(upload => upload.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(upload => upload.Error).HasMaxLength(UploadErrors.ErrorMaxLength);
        // The file until the upload finishes (R-13); PostgreSQL keeps a large value out of the row.
        builder.Property(upload => upload.Content).HasColumnType("bytea");
        builder.Property(upload => upload.Result)
            .HasColumnType("jsonb")
            .HasConversion(
                result => result == null ? null : JsonSerializer.Serialize(result.Value, Json),
                json => json == null ? null : JsonSerializer.Deserialize<SalesUploadResult>(json, Json),
                new ValueComparer<SalesUploadResult?>(
                    (left, right) => JsonSerializer.Serialize(left, Json) == JsonSerializer.Serialize(right, Json),
                    result => JsonSerializer.Serialize(result, Json).GetHashCode(StringComparison.Ordinal),
                    result => result));

        // The queue is read by status, oldest first; the admin list newest first.
        builder.HasIndex(upload => new { upload.Status, upload.CreatedAt });
        builder.HasIndex(upload => upload.CreatedAt);
    }
}
