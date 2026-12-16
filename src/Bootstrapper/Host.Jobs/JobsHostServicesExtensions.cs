using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.DependencyInjection;
using BuildingBlocks.Integrations.OneC.DependencyInjection;
using Catalog.Infrastructure.DependencyInjection;
using Content.Infrastructure.DependencyInjection;
using Identity.Infrastructure.DependencyInjection;
using Media.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.Infrastructure.DependencyInjection;
using Scheduling.Infrastructure.DependencyInjection;
using Work.Infrastructure.DependencyInjection;
using Reports.Infrastructure.DependencyInjection;

namespace Host.Jobs;

public static class JobsHostServicesExtensions
{
    public static IServiceCollection AddJobsHostServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddReadCache();
        services.AddTelegramServices(configuration);
        services.AddCatalogDbContextServices(configuration);
        services.AddCatalogContracts();
        services.AddProductMediaServices();
        services.AddSalesInfrastructure(configuration, includeCatalogReadServices: false);
        services.AddIdentityInfrastructure(configuration);
        services.AddContentInfrastructure(configuration);
        services.AddMediaInfrastructure(configuration);
        services.AddWorkInfrastructure(configuration);
        services.AddSchedulingInfrastructure(configuration);
        services.AddReportsInfrastructure(configuration);

        services.AddOneCIntegrationServices();
        services.AddCatalogIntegrationOneCServices(configuration);

        services.AddScoped<DatabaseMigrationJob>();

        services.AddCatalogJobs();

        return services;
    }
}
