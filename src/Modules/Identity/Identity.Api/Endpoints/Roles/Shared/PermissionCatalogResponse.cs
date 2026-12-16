using Identity.Application.Features.Roles.Shared;

namespace Identity.Api.Endpoints.Roles.Shared;

/// <summary>The permission grid: menu groups with their sections and actions, then the special actions.</summary>
public sealed record PermissionCatalogResponse(
    IReadOnlyList<PermissionGroupResponse> Groups,
    IReadOnlyList<SpecialPermissionResponse> Specials)
{
    public static PermissionCatalogResponse From(PermissionCatalogDto dto) =>
        new(dto.Groups.Select(group => new PermissionGroupResponse(group.Title, group.Sections
                .Select(section => new PermissionSectionResponse(section.Code, section.Title, section.Actions))
                .ToList()))
                .ToList(),
            dto.Specials.Select(special => new SpecialPermissionResponse(special.Code, special.Title)).ToList());
}

public sealed record PermissionGroupResponse(string Title, IReadOnlyList<PermissionSectionResponse> Sections);

/// <param name="Actions"><c>view</c>, <c>edit</c>, <c>delete</c>, as far as the section has them.</param>
public sealed record PermissionSectionResponse(string Code, string Title, IReadOnlyList<string> Actions);

public sealed record SpecialPermissionResponse(string Code, string Title);
