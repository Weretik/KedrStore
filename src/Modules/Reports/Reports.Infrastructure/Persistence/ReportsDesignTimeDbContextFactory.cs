using Microsoft.EntityFrameworkCore.Design;

namespace Reports.Infrastructure.Persistence;

public sealed class ReportsDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ReportsDbContext>
{
    public ReportsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ReportsDbContext>();
        ReportsDbContext.Configure(options,
            "Host=localhost;Database=kedr_design_time;Username=design_time;Password=not-used");
        return new ReportsDbContext(options.Options);
    }
}
