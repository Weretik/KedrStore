using Identity.Application.Features.Roles.Shared;

namespace Identity.Api.Endpoints.Roles.Shared;

/// <param name="Key">The sign-in role name; users and staff accounts name the role by it.</param>
/// <param name="IsLocked">An administrator role: a fixed permission set, cannot be changed or deleted.</param>
/// <param name="Permissions">Codes such as <c>catalog.products:edit</c>; every code for the locked role.</param>
/// <param name="Version">Send it back with a change: a newer saved version answers 409.</param>
public sealed record StaffRoleResponse(
    Guid Id,
    string Key,
    string Title,
    string Description,
    bool IsLocked,
    int UserCount,
    IReadOnlyList<string> Permissions,
    uint Version)
{
    public static StaffRoleResponse From(StaffRoleDto dto) =>
        new(dto.Id, dto.Key, dto.Title, dto.Description, dto.IsLocked, dto.UserCount, dto.Permissions, dto.Version);
}
