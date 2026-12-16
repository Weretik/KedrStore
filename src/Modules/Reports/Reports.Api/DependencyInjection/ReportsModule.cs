using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reports.Api.Endpoints.Deviations;
using Reports.Api.Endpoints.NameLinks;
using Reports.Api.Endpoints.Overview;
using Reports.Api.Endpoints.SalesMonths;
using Reports.Api.Endpoints.SalesUploads;
using Reports.Api.Endpoints.UploadKeys;
using Reports.Application;
using Reports.Infrastructure.DependencyInjection;

namespace Reports.Api.DependencyInjection;

/// <summary>Registers the Reports module (spec reports/001): Application services and validators, Infrastructure, endpoints.</summary>
public static class ReportsModule
{
    public static IServiceCollection AddReportsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddReportsInfrastructure(configuration);
        services.AddValidatorsFromAssembly(typeof(ReportsApplicationAssemblyMarker).Assembly,
            includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapReportsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapSalesMonthsEndpoints();
        endpoints.MapSalesUploadsEndpoints();
        endpoints.MapDeviationsEndpoints();
        endpoints.MapOverviewEndpoints();
        endpoints.MapNameLinksEndpoints();
        endpoints.MapUploadKeysEndpoints();
        return endpoints;
    }
}
