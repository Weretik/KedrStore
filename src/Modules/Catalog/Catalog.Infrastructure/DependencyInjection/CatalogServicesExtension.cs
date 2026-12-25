using Catalog.Contracts.Names;
using Catalog.Infrastructure.Contracts.Names;
using Catalog.Contracts.Reference;
using Catalog.Contracts.Sales;
using Catalog.Infrastructure.Contracts.Sales;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Infrastructure.Integrations.Html;
using Catalog.Infrastructure.Integrations.Excel;
using Catalog.Application.Abstractions.Files;
using Catalog.Infrastructure.Contracts.Products;
using Catalog.Infrastructure.Contracts.Reference;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.ProductMedia.Shared;
using Catalog.Application.Features.ProductMedia.Jobs;
using Catalog.Application.Features.SiteModels.Shared;
using Catalog.Infrastructure.Adapters.Media;
using Media.Contracts.Files;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Catalog.Infrastructure.DependencyInjection;

public static class CatalogServicesExtension
{
    public static IServiceCollection AddCatalogServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICatalogProductListReader, CatalogProductListReader>();
        services.AddSingleton<IHtmlSanitizerService, HtmlSanitizerService>();
        services.AddScoped<ISiteModelDescriptionCleaner, SiteModelDescriptionCleaner>();
        services.AddScoped<SiteModelDescriptionPictures>();
        services.AddScoped<IMediaFileChangeListener, SiteModelMediaFileChangeListener>();
        services.AddSingleton<IRetailPriceSheetReader, ClosedXmlRetailPriceSheetReader>();
        services.AddSingleton<IProductExportWriter, ClosedXmlProductExportWriter>();
        services.AddCatalogContracts();
        services.AddProductMediaServices();

        return services;
    }

    /// <summary>
    /// Product photos and schemes from the media library: the port to Media, the listener for file replace and
    /// delete, and the link job. Needs the Media infrastructure registered too.
    /// </summary>
    public static IServiceCollection AddProductMediaServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IProductMediaLibrary, ProductMediaLibrary>();
        services.AddScoped<IAttributeSwatchStorage, AttributeSwatchStorage>();
        services.AddScoped<IModelDocumentFiles, ModelDocumentFiles>();
        services.AddScoped<ProductMediaFileChanges>();
        services.AddScoped<IMediaFileChangeListener, CatalogMediaFileChangeListener>();
        services.AddScoped<LinkProductMediaJob>();
        services.AddScoped<ArrangeProductMediaFoldersJob>();

        return services;
    }

    /// <summary>Implementations of Catalog.Contracts that other modules use.</summary>
    public static IServiceCollection AddCatalogContracts(this IServiceCollection services)
    {
        services.AddScoped<ICatalogReferenceDataReader, CatalogReferenceDataReader>();
        services.AddScoped<ICatalogSalesReader, CatalogSalesReader>();
        services.AddScoped<ICatalogProductNames, CatalogProductNames>();

        return services;
    }
}
