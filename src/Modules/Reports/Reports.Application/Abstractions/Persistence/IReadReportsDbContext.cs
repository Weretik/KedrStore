namespace Reports.Application.Abstractions.Persistence;

/// <summary>Read access for queries; writes go through <see cref="IReportsRepository{T}"/>.</summary>
public interface IReadReportsDbContext
{
    DbSet<SalesMonth> SalesMonths { get; }
    DbSet<SalesLine> SalesLines { get; }
    DbSet<NameLink> NameLinks { get; }
    DbSet<UploadKey> UploadKeys { get; }
    DbSet<SalesUpload> SalesUploads { get; }
}
