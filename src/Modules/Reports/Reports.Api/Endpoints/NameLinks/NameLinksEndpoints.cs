using BuildingBlocks.Api.Authorization;
using Identity.Contracts.Authorization;
using Reports.Api.Endpoints.NameLinks.GetAdminLinkCandidates;
using Reports.Api.Endpoints.NameLinks.GetAdminNameLinks;
using Reports.Api.Endpoints.NameLinks.LinkAdminName;
using Reports.Api.Endpoints.NameLinks.MarkAdminNameNotInAdmin;

namespace Reports.Api.Endpoints.NameLinks;

/// <summary>Spec reports/001 R-7, R-8, R-10: report names linked with Admin products and clients. Administrator only (R-9).</summary>
public static class NameLinksEndpoints
{
    public static IEndpointRouteBuilder MapNameLinksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("api/admin/reports/sales/name-links")
            .WithTags("AdminReports")
            .RequirePermission(PermissionCodes.Sections.ReportsSales);
        GetAdminNameLinksEndpoint.Map(group);
        GetAdminLinkCandidatesEndpoint.Map(group);
        LinkAdminNameEndpoint.Map(group);
        MarkAdminNameNotInAdminEndpoint.Map(group);
        return endpoints;
    }
}
