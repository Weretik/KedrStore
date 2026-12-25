using BuildingBlocks.Api.Authorization;
using Catalog.Api.Endpoints.SiteModelDocuments.GetAdminSiteModelDocuments;
using Catalog.Api.Endpoints.SiteModelDocuments.SetAdminSiteModelDocuments;
using Catalog.Api.Endpoints.SiteModelDocuments.UploadAdminSiteModelDocumentFile;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Catalog.Api.Endpoints.SiteModelDocuments;

/// <summary>Documents of site models (spec catalog/016): PDF files a visitor downloads on the model page.</summary>
public static class SiteModelDocumentsEndpoints
{
    public static IEndpointRouteBuilder MapSiteModelDocumentsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var documents = endpoints.MapGroup("api/admin/site-models")
            .WithTags("AdminSiteModelDocuments")
            .RequirePermission(PermissionCodes.Sections.CatalogShowcase, PermissionCodes.Sections.CatalogProducts,
                PermissionCodes.Sections.CatalogCategories);
        GetAdminSiteModelDocumentsEndpoint.Map(documents);
        SetAdminSiteModelDocumentsEndpoint.Map(documents);
        UploadAdminSiteModelDocumentFileEndpoint.Map(documents);

        return endpoints;
    }
}
