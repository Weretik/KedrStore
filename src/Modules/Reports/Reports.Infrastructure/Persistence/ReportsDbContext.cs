using BuildingBlocks.Infrastructure.Outbox.Persistence;
using BuildingBlocks.Infrastructure.Persistence;
using Reports.Domain.CodeLinks;
using Reports.Domain.SalesUploads;
using Reports.Domain.StockMonths;
using Reports.Domain.StockMonths.Rows;
using Reports.Domain.StockUploads;

namespace Reports.Infrastructure.Persistence;

/// <summary>
/// Uploaded sales and movement reports, their upload queues, name and code links and the module's outbox in their own PostgreSQL schema with
/// their own migration history.
/// </summary>
public sealed class ReportsDbContext(DbContextOptions<ReportsDbContext> options)
    : DbContext(options), IReadReportsDbContext, IReportsChangeTracker
{
    public const string Schema = "reports";
    public const string MigrationsHistoryTable = "__EFMigrationsHistory";

    public DbSet<SalesMonth> SalesMonths => Set<SalesMonth>();
    public DbSet<SalesLine> SalesLines => Set<SalesLine>();
    public DbSet<NameLink> NameLinks => Set<NameLink>();
    public DbSet<SalesUpload> SalesUploads => Set<SalesUpload>();
    public DbSet<StockMonth> StockMonths => Set<StockMonth>();
    public DbSet<StockRow> StockRows => Set<StockRow>();
    public DbSet<StockUpload> StockUploads => Set<StockUpload>();
    public DbSet<CodeLink> CodeLinks => Set<CodeLink>();
    public DbSet<HiddenStockCode> HiddenStockCodes => Set<HiddenStockCode>();

    void IReportsChangeTracker.Clear() => ChangeTracker.Clear();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddKernelIds();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReportsDbContext).Assembly);
        modelBuilder.ApplyOutbox(Schema);
    }

    public static void Configure(DbContextOptionsBuilder options, string connectionString)
        => options.UseNpgsql(connectionString,
            npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, Schema));
}
