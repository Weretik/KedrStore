using BuildingBlocks.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reports.Application.Abstractions.Directory;
using Reports.Application.Abstractions.Files;
using Reports.Infrastructure.Adapters.Catalog;
using Reports.Infrastructure.Adapters.Sales;
using Reports.Infrastructure.Adapters.Scheduling;
using Reports.Application.Features.NameLinks.Shared;
using Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;
using Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;
using Reports.Application.Features.Uploads.Messages;
using Reports.Application.Features.Uploads.Queue;
using Reports.Infrastructure.Integrations.Excel;

namespace Reports.Infrastructure.DependencyInjection;

public static class ReportsInfrastructure
{
    /// <summary>
    /// The Reports database, repository, report file reader, the outbox, the name directories over the Catalog and Sales
    /// contracts (those modules register the contracts themselves) and the upload processing the tasks job runs.
    /// </summary>
    public static IServiceCollection AddReportsInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");

        services.AddDbContext<ReportsDbContext>(options => ReportsDbContext.Configure(options, connectionString));
        services.AddScoped<IReadReportsDbContext>(sp => sp.GetRequiredService<ReportsDbContext>());
        services.AddScoped<IReportsChangeTracker>(sp => sp.GetRequiredService<ReportsDbContext>());
        services.AddScoped<IReportsOutbox, ReportsOutbox>();
        services.AddOutbox<ReportsDbContext>(ReportsDbContext.Schema);
        services.AddOutboxHandler<SalesUploadQueued, UploadTaskStarter<SalesUploadQueued>>(SalesUploadQueued.TypeName);
        services.AddOutboxHandler<StockUploadQueued, UploadTaskStarter<StockUploadQueued>>(StockUploadQueued.TypeName);
        services.AddScoped(typeof(IReportsRepository<>), typeof(ReportsEfRepository<>));
        services.AddSingleton<IReportFileReader, OpenXmlReportReader>();
        services.AddScoped<INameDirectory, ProductNameDirectory>();
        services.AddScoped<INameDirectory, BuyerNameDirectory>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDatabaseMigrator, DbMigrator<ReportsDbContext>>();

        // R-13, reports/003 S-2: the processing runs in the tasks job (Host.Jobs); the API registers it too, for its tests.
        services.AddScoped<NameDirectories>();
        services.AddScoped<AutoLinker>();
        services.AddScoped<SalesUploadProcessor>();
        services.AddScoped<StockUploadProcessor>();
        services.AddScoped<ProcessReportUploadsJob>();
        return services;
    }
}
