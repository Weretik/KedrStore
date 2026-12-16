using BuildingBlocks.Infrastructure.Persistence;

namespace Reports.Infrastructure.Persistence;

/// <summary>Uploaded sales reports and name links in their own PostgreSQL schema with their own migration history.</summary>
public sealed class ReportsDbContext(DbContextOptions<ReportsDbContext> options)
    : DbContext(options), IReadReportsDbContext
{
    public const string Schema = "reports";
    public const string MigrationsHistoryTable = "__EFMigrationsHistory";

    public DbSet<SalesMonth> SalesMonths => Set<SalesMonth>();
    public DbSet<SalesLine> SalesLines => Set<SalesLine>();
    public DbSet<NameLink> NameLinks => Set<NameLink>();
    public DbSet<UploadKey> UploadKeys => Set<UploadKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddKernelIds();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReportsDbContext).Assembly);
    }

    public static void Configure(DbContextOptionsBuilder options, string connectionString)
        => options.UseNpgsql(connectionString,
            npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, Schema));
}
