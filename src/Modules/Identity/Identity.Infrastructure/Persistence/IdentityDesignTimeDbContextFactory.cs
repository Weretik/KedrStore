using Microsoft.EntityFrameworkCore.Design;

namespace Identity.Infrastructure.Persistence;

/// <summary>Builds the context for <c>dotnet ef</c> without starting a host; it never connects.</summary>
public sealed class IdentityDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppIdentityDbContext>
{
    public AppIdentityDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppIdentityDbContext>()
            .UseNpgsql("Host=localhost;Database=kedr_design_time;Username=design_time;Password=not-used",
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AppIdentityDbContext.Schema));
        return new AppIdentityDbContext(options.Options);
    }
}
