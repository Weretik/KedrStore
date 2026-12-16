using Microsoft.Extensions.DependencyInjection.Extensions;
using Reports.Application.Abstractions.Directory;
using Reports.Application.Abstractions.Files;
using Reports.Infrastructure.Adapters.Catalog;
using Reports.Infrastructure.Adapters.Sales;
using Reports.Infrastructure.Integrations.Excel;

namespace Reports.Infrastructure.DependencyInjection;

public static class ReportsInfrastructure
{
    /// <summary>
    /// The Reports database, repository, report file reader, and the name directories over the Catalog and Sales
    /// contracts (those modules register the contracts themselves).
    /// </summary>
    public static IServiceCollection AddReportsInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");

        services.AddDbContext<ReportsDbContext>(options => ReportsDbContext.Configure(options, connectionString));
        services.AddScoped<IReadReportsDbContext>(sp => sp.GetRequiredService<ReportsDbContext>());
        services.AddScoped(typeof(IReportsRepository<>), typeof(ReportsEfRepository<>));
        services.AddSingleton<ISalesReportReader, ClosedXmlSalesReportReader>();
        services.AddScoped<INameDirectory, ProductNameDirectory>();
        services.AddScoped<INameDirectory, BuyerNameDirectory>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDatabaseMigrator, DbMigrator<ReportsDbContext>>();
        return services;
    }
}
