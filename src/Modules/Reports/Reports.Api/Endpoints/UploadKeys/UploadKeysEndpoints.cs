using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.UploadKeys.CreateAdminUploadKey;
using Reports.Api.Endpoints.UploadKeys.GetAdminUploadKey;
using Reports.Api.Endpoints.UploadKeys.RevokeAdminUploadKey;

namespace Reports.Api.Endpoints.UploadKeys;

/// <summary>Spec reports/001 R-12: the key of the upload script. Administrator only.</summary>
public static class UploadKeysEndpoints
{
    public static IEndpointRouteBuilder MapUploadKeysEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/upload-key")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminUploadKeyEndpoint.Map(group);
        CreateAdminUploadKeyEndpoint.Map(group);
        RevokeAdminUploadKeyEndpoint.Map(group);
        return endpoints;
    }
}
