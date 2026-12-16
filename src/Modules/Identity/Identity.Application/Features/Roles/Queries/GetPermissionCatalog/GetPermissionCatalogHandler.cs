using Identity.Application.Features.Roles.Shared;
using Identity.Domain.Roles.Catalog;

namespace Identity.Application.Features.Roles.Queries.GetPermissionCatalog;

/// <summary>R-1: the fixed catalog in menu order, grouped as the Admin menu groups its pages.</summary>
public sealed class GetPermissionCatalogHandler : IQueryHandler<GetPermissionCatalogQuery, Result<PermissionCatalogDto>>
{
    private static readonly PermissionCatalogDto Catalog = new(
        PermissionCatalog.Sections
            .GroupBy(section => section.Group)
            .Select(group => new PermissionGroupDto(group.Key, group
                .Select(section => new PermissionSectionDto(section.Code, section.Title,
                    section.Actions.Select(PermissionCatalog.ActionName).ToArray()))
                .ToArray()))
            .ToArray(),
        PermissionCatalog.Specials.Select(special => new SpecialPermissionDto(special.Code, special.Title)).ToArray());

    public ValueTask<Result<PermissionCatalogDto>> Handle(GetPermissionCatalogQuery query,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result.Success(Catalog));
}
