using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Media.Api.Endpoints.Folders.GetMediaFolderTree;

using Media.Api.Endpoints.Folders.DeleteMediaFolder;
using Media.Api.Endpoints.Folders.CreateMediaFolder;
using Media.Api.Endpoints.Folders.UpdateMediaFolder;

namespace Media.Api.Endpoints.Folders;

/// <summary>Folders of the media library. Delete needs its own permission.</summary>
public static class FoldersEndpoints
{
    public static IEndpointRouteBuilder MapFoldersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("api/admin/media/folders")
            .WithTags("AdminMediaFolders")
            .RequirePermission(PermissionCodes.Sections.CatalogMedia, PermissionCodes.Sections.CatalogProducts, PermissionCodes.Sections.CatalogShowcase, PermissionCodes.Sections.CatalogCategories, PermissionCodes.Sections.SiteArticles, PermissionCodes.Sections.SiteGallery, PermissionCodes.Sections.SiteHome);
        GetMediaFolderTreeEndpoint.Map(admin);
        CreateMediaFolderEndpoint.Map(admin);
        UpdateMediaFolderEndpoint.Map(admin);
        DeleteMediaFolderEndpoint.Map(admin);

        return endpoints;
    }
}
